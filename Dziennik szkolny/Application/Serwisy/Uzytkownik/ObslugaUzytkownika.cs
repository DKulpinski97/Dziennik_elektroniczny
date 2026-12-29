using Dziennik_szkolny.Application.Interfejsy;
using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Application.Mapery;
using Dziennik_szkolny.Application.Modele.Uzytkownik;
using Dziennik_szkolny.Application.Walidacja.Uzytkownik;
using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Dziennik_szkolny.ViewModel.Uzytkownik;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using System.Security.Claims;

namespace Dziennik_szkolny.Application.Serwisy.Uzytkownik
{
    public class ObslugaUzytkownika : IObslugaUzytkownika
    {
        private readonly IWeryfikacjaDanychLogowania _weryfikacjaDanychLogowania;
        private readonly IPobierajRole _pobierajRole;
        private readonly WalidacjaDanychUzytkownika _walidacjaDanychUzytkownika;
        private readonly IZarzadzajUzytkownikem _zarzadzajUzytkownikiem;
        private readonly IPobierajUzytkownika _pobierajUzytkownika;
        private readonly IJednostkaPracy _jednostkaPracy;
        private readonly MapowanieUzytkownika _mapowanieUzytkownika = new MapowanieUzytkownika();
        private readonly DaneStartowe _daneStartowe;
        private readonly IPobierajUprawnieniaRoli _pobierajUprawnieniaRoli;
        private readonly ILogger<ObslugaUzytkownika> _logger;
        private static readonly StringComparer comparer = StringComparer.Create(new CultureInfo("pl-PL"), ignoreCase: false);

        public ObslugaUzytkownika(
            IWeryfikacjaDanychLogowania weryfikacjaDanychLogowania,
            IPobierajRole pobierajRole,
            IZarzadzajUzytkownikem zarzadzajUzytkownikema,
            IPobierajUzytkownika pobierajUzytkownika,
            WalidacjaDanychUzytkownika walidacjaDanychUzytkownika,
            IJednostkaPracy jednostkaPracy,
            DaneStartowe daneStartowe,
            IPobierajUprawnieniaRoli pobierajUprawnieniaRoli,
            ILogger<ObslugaUzytkownika> logger)
        {
            _weryfikacjaDanychLogowania = weryfikacjaDanychLogowania;
            _pobierajRole = pobierajRole;
            _walidacjaDanychUzytkownika = walidacjaDanychUzytkownika;
            _zarzadzajUzytkownikiem = zarzadzajUzytkownikema;
            _pobierajUzytkownika = pobierajUzytkownika;
            _jednostkaPracy = jednostkaPracy;
            _daneStartowe = daneStartowe;
            _pobierajUprawnieniaRoli = pobierajUprawnieniaRoli;
            _logger = logger;
        }
        public async Task<(string Komunikat, bool CzyUdane)> DodajUzytkownikaAsync(DodajUzytkownikaViewModel dodajUzytkownikaViewModel, ClaimsPrincipal zalogowanyUzytkownik)
        {
            if (dodajUzytkownikaViewModel.Login != dodajUzytkownikaViewModel.Login?.Trim())
            {
                return ("Login nie może zawierać spacji na początku ani na końcu.", false);
            }
            // Sprawdzenie czy istnieją role o podanych identyfikatorach
            if (!await _pobierajRole.CzyIstniejaRoleAsync(dodajUzytkownikaViewModel.WybraneRole))
            {
                return ("Nie znaleziono jednej lub więcej wybranych ról.", false);
            }

            if (!await CzyMozeNadacRoleAsync(zalogowanyUzytkownik, dodajUzytkownikaViewModel.WybraneRole))
            {
                return ("Nie masz uprawnień do nadania jednej lub więcej wybranych ról.", false);
            }

            var walidacja = WalidujPodstawoweDane(dodajUzytkownikaViewModel.Haslo, dodajUzytkownikaViewModel.Telefon, dodajUzytkownikaViewModel.Pesel, true);

            if (!walidacja.CzyPoprawne)
            {
                return (walidacja.Komunikat, false);
            }

            // Sprawdzenie loginu
            if (await _weryfikacjaDanychLogowania.CzyIstniejeLoginAsync(dodajUzytkownikaViewModel.Login))
            {
                return ("Użytkownik o takim loginie już istnieje.", false);
            }

            // Sprawdzenie PESEL
            if (await _pobierajUzytkownika.CzyPeselIstniejeAsync(dodajUzytkownikaViewModel.Pesel))
            {
                return ("Użytkownik o takim PESELu już istnieje.", false);
            }

            // Sprawdzenie emaila
            if (await _weryfikacjaDanychLogowania.CzyIstniejeEmailAsync(dodajUzytkownikaViewModel.Email))
            {
                return ("Użytkownik o takim emailu już istnieje.", false);
            }

            await _jednostkaPracy.RozpocznijTransakcjeAsync();

            try
            {
                // Dodanie konta
                if (!await _zarzadzajUzytkownikiem.DodajUzytkownikaAsync(dodajUzytkownikaViewModel))
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie udało się dodać użytkownika.", false);
                }

                var nowyUzytkownik = await _pobierajUzytkownika.PobierzUzytkownikaPoLoginieAsync(dodajUzytkownikaViewModel.Login);

                // Dodaj role użytkownikowi
                if (!await _zarzadzajUzytkownikiem.DodajRoleUzytkownikowiAsync(nowyUzytkownik, dodajUzytkownikaViewModel.WybraneRole))
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie udało się przypisać ról.", false);
                }

                // Dodanie informacji użytkownika
                if (!await _zarzadzajUzytkownikiem.DodajInformacjeUzytkownikaAsync(nowyUzytkownik, dodajUzytkownikaViewModel))
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie udało się dodać informacji o użytkowniku.", false);
                }

                await _jednostkaPracy.ZatwierdzAsync();

                return ("Użytkownik dodany", true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas dodawania użytkownika {Login}", dodajUzytkownikaViewModel.Login);

                try
                {
                    await _jednostkaPracy.CofnijAsync();
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Błąd podczas wycofywania zmian dodaj użytkownika {Login}", dodajUzytkownikaViewModel.Login);
                }

                return ("Błąd: Nie udało się dodać użytkownika. Błąd systemu, spróbuj ponownie.", false);
            }
        }

        public async Task<(string Komunikat, bool CzyUdane)> EdytujUzytkownikaAsync(EdytujUzytkownikaViewModel edytujUzytkownikaViewModel, ClaimsPrincipal zalogowanyUzytkownik)
        {
            if (edytujUzytkownikaViewModel.Login != edytujUzytkownikaViewModel.Login?.Trim())
            {
                return ("Login nie może zawierać spacji na początku ani na końcu.", false);
            }
            // Sprawdzenie czy istnieją role o podanych identyfikatorach
            if (!await _pobierajRole.CzyIstniejaRoleAsync(edytujUzytkownikaViewModel.WybraneRole))
            {
                return ("Nie znaleziono jednej lub więcej wybranych ról.", false);
            }

            // Zgodne z konfiguracją ASP.NET Core Identity
            bool zmianaHasla = !string.IsNullOrEmpty(edytujUzytkownikaViewModel.Haslo);

            if (!await CzyMozeNadacRoleAsync(zalogowanyUzytkownik, edytujUzytkownikaViewModel.WybraneRole))
            {
                return ("Nie masz uprawnień do nadania jednej lub więcej wybranych ról.", false);
            }

            var walidacja = WalidujPodstawoweDane(edytujUzytkownikaViewModel.Haslo, edytujUzytkownikaViewModel.Telefon, edytujUzytkownikaViewModel.Pesel, zmianaHasla);

            if (!walidacja.CzyPoprawne)
            {
                return (walidacja.Komunikat, false);
            }

            // Sprawdzenie czy PESEL jest unikalny
            if (await _pobierajUzytkownika.CzyIstniejeInnyUzytkownikOTymPeseluAsync(edytujUzytkownikaViewModel.Pesel, edytujUzytkownikaViewModel.IdUzytkownika))
            {
                return ("Użytkownik o takim PESELu już istnieje.", false);
            }

            // Sprawdzenie loginu
            if (await _weryfikacjaDanychLogowania.CzyIstniejeInnyLoginAsync(edytujUzytkownikaViewModel.Login, edytujUzytkownikaViewModel.IdUzytkownika))
            {
                return ("Użytkownik o takim loginie już istnieje.", false);
            }

            // Sprawdzenie emaila
            if (await _weryfikacjaDanychLogowania.CzyIstniejeInnyEmailAsync(edytujUzytkownikaViewModel.Email, edytujUzytkownikaViewModel.IdUzytkownika))
            {
                return ("Użytkownik o takim emailu już istnieje.", false);
            }

            await _jednostkaPracy.RozpocznijTransakcjeAsync();

            try
            {
                // Aktualizacja Identity
                if (!await _zarzadzajUzytkownikiem.EdytujUzytkownikaAsync(edytujUzytkownikaViewModel, zmianaHasla))
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie udało się zaktualizować danych logowania.", false);
                }

                // Aktualizacja danych osobowych
                var informacje = await _pobierajUzytkownika.PobierzInformacjeUzytkownikaPoIdLoginu(edytujUzytkownikaViewModel.IdUzytkownika);

                if (informacje == null)
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie znaleziono danych użytkownika.", false);
                }

                _mapowanieUzytkownika.MapujNaInformacjeUzytkownika(informacje, edytujUzytkownikaViewModel);

                if (!await _zarzadzajUzytkownikiem.EdytujInformacjeUzytkownikaAsync(informacje))
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie udało się zaktualizować danych użytkownika.", false);
                }

                // Aktualizacja ról
                var uzytkownik = await _pobierajUzytkownika.PobierzUzytkownikaPoLoginieAsync(edytujUzytkownikaViewModel.Login);

                if (uzytkownik == null)
                {
                    await _jednostkaPracy.CofnijAsync();
                    return ("Nie znaleziono użytkownika.", false);
                }

                // Pobranie obecnych ról
                var obecneRole = await _pobierajRole.PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(edytujUzytkownikaViewModel.IdUzytkownika);

                //sprawdzenie, czy zestaw ról uległ zmianie
                bool zmianaRol = !obecneRole.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(edytujUzytkownikaViewModel.WybraneRole);
                if (zmianaRol)
                {
                    if (!await _zarzadzajUzytkownikiem.UsunWszystkieRoleUzytkownikowiAsync(edytujUzytkownikaViewModel.Login))
                    {
                        await _jednostkaPracy.CofnijAsync();
                        return ("Nie udało się zmienić ról.", false);
                    }

                    if (!await _zarzadzajUzytkownikiem.DodajRoleUzytkownikowiAsync(uzytkownik, edytujUzytkownikaViewModel.WybraneRole))
                    {
                        await _jednostkaPracy.CofnijAsync();
                        return ("Nie udało się zmienić ról lub nie wybrano roli.", false);
                    }
                }

                // Aktualizacja stempla bezpieczeństwa w przypadku zmiany hasła lub przypisanych ról
                if (zmianaHasla || zmianaRol)
                {
                    var wynikStamp = await _zarzadzajUzytkownikiem.AktualizujSecurityStampAsync(uzytkownik.Id);

                    if (!wynikStamp)
                    {
                        await _jednostkaPracy.CofnijAsync();
                        return ("Nie udało się zaktualizować zabezpieczeń konta użytkownika.", false);
                    }
                }

                await _jednostkaPracy.ZatwierdzAsync();

                return ("Dane użytkownika zostały zmienione.", true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas edycji użytkownika {IdUzytkownika}", edytujUzytkownikaViewModel.IdUzytkownika);

                try
                {
                    await _jednostkaPracy.CofnijAsync();
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Błąd podczas wycofywania zmian użytkownika {IdUzytkownika}", edytujUzytkownikaViewModel.IdUzytkownika);
                }

                return ("Błąd: Wystąpił błąd podczas edycji użytkownika.", false);
            }
        }


        public async Task<ListaUzytkownikow> PodzielUzytkownikowNaRodzicowIPracownikowAsync(ClaimsPrincipal user)
        {
            var wynik = new ListaUzytkownikow();

            var idRolDoZarzadzania = await _pobierajUprawnieniaRoli.PobierzIdRolKtorymiMozeZarzadzacAsync(user);

            var uzytkownicy = await _pobierajUzytkownika.PobierzUzytkownikowPoIdRolAsync(idRolDoZarzadzania);

            var informacje = await _pobierajUzytkownika.PobierzUzytkownikowImieINazwiskoIIDPoLiscieID(uzytkownicy.Select(u => u.Id).ToList());

            var informacjePoId = informacje.ToDictionary(x => x.IdUzytkownika);

            foreach (var uzytkownik in uzytkownicy)
            {
                if (!informacjePoId.TryGetValue(uzytkownik.Id, out var dane))
                {
                    continue;
                }

                var element = new SelectListItem
                {
                    Value = uzytkownik.Id,
                    Text = $"{dane.Imie} {dane.Nazwisko}"
                };

                if (uzytkownik.Role.Any(r => _daneStartowe.RolePracownika.Contains(r)) ||
                    !uzytkownik.Role.Contains(NazwyRoli.Rodzic))
                {
                    wynik.Pracownicy.Add(element);
                }
                else
                {
                    wynik.Rodzice.Add(element);
                }
            }
            wynik.Rodzice = wynik.Rodzice.OrderBy(x => x.Text, comparer).ToList();
            wynik.Pracownicy = wynik.Pracownicy.OrderBy(x => x.Text, comparer).ToList();
            return wynik;
        }
        private async Task<bool> CzyMozeNadacRoleAsync(ClaimsPrincipal zalogowanyUzytkownik, List<string> wybraneRole)
        {
            var idRolDoZarzadzania = await _pobierajUprawnieniaRoli.PobierzIdRolKtorymiMozeZarzadzacAsync(zalogowanyUzytkownik);
            if (idRolDoZarzadzania.Count == 0)
            {
                return false;
            }
            return wybraneRole.All(rolaId => idRolDoZarzadzania.Contains(rolaId));
        }
        private (bool CzyPoprawne, string Komunikat) WalidujPodstawoweDane(string haslo, string telefon, string pesel, bool sprawdzHaslo)
        {
            if (sprawdzHaslo && !_walidacjaDanychUzytkownika.CzyHasloPrawidlowe(haslo))
            {
                return (false, OgraniczeniaHasla.KomunikatBledu);
            }

            if (!_walidacjaDanychUzytkownika.CzyPoprawnyTelefon(telefon))
            {
                return (false, "Telefon musi zawierać dokładnie 9 cyfr.");
            }

            if (!_walidacjaDanychUzytkownika.CzyPoprawnyPesel(pesel))
            {
                return (false, "Podany numer PESEL jest niepoprawny.");
            }

            return (true, string.Empty);
        }
    }
}