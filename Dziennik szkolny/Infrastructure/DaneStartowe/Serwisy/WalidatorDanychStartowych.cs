using Dziennik_szkolny.Application.Interfejsy.DaneStartowe;
using Dziennik_szkolny.Domain.Stale;

namespace Dziennik_szkolny.Infrastructure.DaneStartowe.Serwisy
{
    public class WalidatorDanychStartowych : IWalidatorDanychStartowych
    {
        private readonly DaneStartowe _daneStartowe;

        public WalidatorDanychStartowych(DaneStartowe daneStartowe)
        {
            _daneStartowe = daneStartowe;
        }
        public void WeryfikacjeDanychStartowych()
        {
            SprawdzanieRol();
            SprawdzanieUzytkownika();
            SprawdzanieKlasy();
            SprawdzanieUcznia();
            SprawdzaniePrzedmiotowIPlanu();
        }
        private void SprawdzanieRol()
        {
            // Sprawdzanie ról systemowych.
            var brakujaceRole = _daneStartowe.RolePracownika.Except(_daneStartowe.Role).ToList();

            if (brakujaceRole.Any())
            {
                throw new InvalidOperationException($"W rolach nie ma wszystkich ról pracowników. Brakujące role: {string.Join(", ", brakujaceRole)}");
            }

            // Sprawdzanie czy jest przynajmniej jeden SuperAdmin. 
            if (!_daneStartowe.PrzypisanieRoli.Any(x => x.Role.Contains(NazwyRoli.SuperAdmin)))
            {
                throw new InvalidOperationException("Żaden użytkownik nie ma przypisanej roli SuperAdmin");
            }

            // Sprawdzanie, czy każdy login z przypisaną rolą istnieje.
            var loginyBezUzytkownika = _daneStartowe.PrzypisanieRoli
                .Select(x => x.Login)
                .Except(_daneStartowe.Loginy.Select(x => x.Login))
                .ToList();

            if (loginyBezUzytkownika.Any())
            {
                throw new InvalidOperationException($"Przypisano role do nieistniejących loginów: {string.Join(", ", loginyBezUzytkownika)}");
            }
        }

        private void SprawdzanieUzytkownika()
        {
            // Powielenie loginów.
            if (_daneStartowe.Loginy.GroupBy(x => x.Login, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            {
                throw new InvalidOperationException("Wykryto zduplikowane loginy (bez rozróżniania wielkości liter).");
            }

            // Powielenie email 
            if (_daneStartowe.Loginy.GroupBy(x => x.Email, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            {
                throw new InvalidOperationException("Wykryto zduplikowane adresy e-mail (bez rozróżniania wielkości liter).");
            }

            // Sprawdzanie czy każdy login ma role. 
            var loginyBezRoli = _daneStartowe.PrzypisanieRoli
            .Where(x => x.Role == null || x.Role.Count == 0)
            .Select(x => x.Login)
            .ToList();

            if (loginyBezRoli.Any())
            {
                throw new InvalidOperationException($"Loginy bez przypisanej roli: {string.Join(", ", loginyBezRoli)}");
            }

            // Sprawdzanie, czy każdemu loginowi przypisano rolę.
            var loginBezPrzypisanejRoli = _daneStartowe.Loginy
            .Select(x => x.Login)
            .Except(_daneStartowe.PrzypisanieRoli.Select(x => x.Login))
            .ToList();

            if (loginBezPrzypisanejRoli.Any())
            {
                throw new InvalidOperationException($"Nie przypisano żadnej roli do następujących loginów: {string.Join(", ", loginBezPrzypisanejRoli)}");
            }

            // Sprawdzanie, czy informacje dodatkowe nie zawierają zduplikowanych loginów.
            if (_daneStartowe.Informacje.GroupBy(x => x.Login).Any(g => g.Count() > 1))
            {
                throw new InvalidOperationException("Wykryto zduplikowane loginy w informacjach dodatkowych.");
            }

            // Sprawdzanie braku informacji dodatkowej dla użytkownika.
            var brakujaceLoginy = _daneStartowe.Loginy
            .Where(x => x.Login != LoginyStartowe.SuperAdmin)
            .Select(x => x.Login)
            .Except(_daneStartowe.Informacje.Select(x => x.Login))
            .ToList();

            if (brakujaceLoginy.Any())
            {
                throw new InvalidOperationException($"Brakuje informacji dodatkowych dla następujących loginów: {string.Join(", ", brakujaceLoginy)}");
            }
        }

        private void SprawdzanieKlasy()
        {
            // Sprawdzanie czy istnieją klasy.
            if (_daneStartowe.Klasy.Count == 0)
            {
                throw new InvalidOperationException("Nie przygotowano żadnej klasy");
            }

            // Sprawdzanie, czy wychowawca istnieje i posiada rolę Nauczyciel.
            var klasyZNieprawidlowymWychowawca = _daneStartowe.Klasy
            .Where(k => !_daneStartowe.PrzypisanieRoli.Any(r =>
                r.Login == k.LoginWychowawcy &&
                r.Role != null &&
                r.Role.Contains(NazwyRoli.Nauczyciel)))
            .Select(k => $"Oznaczenie {k.Oznaczenie}, Login ({k.LoginWychowawcy})")
            .ToList();

            if (klasyZNieprawidlowymWychowawca.Any())
            {
                throw new InvalidOperationException($"Wychowawca nie istnieje lub nie posiada roli Nauczyciel. Nieprawidłowe przypisania: {string.Join(", ", klasyZNieprawidlowymWychowawca)}");
            }

            // Sprawdzanie, czy klasy nie mają zduplikowanego oznaczenia i roku rozpoczęcia.
            var zduplikowaneKlasy = _daneStartowe.Klasy
                .GroupBy(k => new { k.Oznaczenie, k.RokRozpoczecia })
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key.Oznaczenie}, Rok rozpoczęcia: {g.Key.RokRozpoczecia}")
                .ToList();

            if (zduplikowaneKlasy.Any())
            {
                throw new InvalidOperationException($"Wykryto zduplikowane klasy (oznaczenie i rok rozpoczęcia): {string.Join(", ", zduplikowaneKlasy)}");
            }

        }

        private void SprawdzanieUcznia()
        {
            // Sprawdzanie czy uczeń ma pesel i każdy jest unikalny.
            var zduplikowanePesele = _daneStartowe.Uczniowie
            .GroupBy(x => x.Pesel)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

            if (zduplikowanePesele.Any())
            {
                throw new InvalidOperationException($"Znaleziono zduplikowane numery PESEL: {string.Join(", ", zduplikowanePesele)}");
            }

            // sprawdzanie czy każdy uczeń ma opiekuna.
            var uczniowieBezOpiekuna1 = _daneStartowe.Uczniowie
            .Where(u => string.IsNullOrWhiteSpace(u.Opiekun1Login) ||
                !_daneStartowe.Loginy.Any(l => l.Login == u.Opiekun1Login))
            .Select(u => u.Pesel)
            .ToList();

            if (uczniowieBezOpiekuna1.Any())
            {
                throw new InvalidOperationException($"Brak przypisanego lub istniejącego opiekuna 1 dla uczniów o numerach PESEL: {string.Join(", ", uczniowieBezOpiekuna1)}");
            }

            // Sprawdzanie, czy podany opiekun 2 istnieje.
            var uczniowieZNieistniejacymOpiekunem2 = _daneStartowe.Uczniowie
            .Where(u => !string.IsNullOrWhiteSpace(u.Opiekun2Login) &&
                !_daneStartowe.Loginy.Any(l => l.Login == u.Opiekun2Login))
            .Select(u => u.Pesel)
            .ToList();

            if (uczniowieZNieistniejacymOpiekunem2.Any())
            {
                throw new InvalidOperationException($"Podany opiekun 2 nie istnieje wśród loginów dla uczniów o numerach PESEL: {string.Join(", ", uczniowieZNieistniejacymOpiekunem2)}");
            }

            // Sprawdzanie, czy klasa przypisana uczniowi istnieje na liście klas.
            var uczniowieZNieistniejacaKlasa = _daneStartowe.Uczniowie
            .Where(u => !_daneStartowe.Klasy.Any(k =>
                k.Oznaczenie == u.OznaczenieKlasy &&
                k.RokRozpoczecia == u.RokRozpoczeciaKlasy))
            .Select(u => $"PESEL: {u.Pesel}, klasa: {u.OznaczenieKlasy} (rok rozpoczęcia: {u.RokRozpoczeciaKlasy})")
            .ToList();

            if (uczniowieZNieistniejacaKlasa.Any())
            {
                throw new InvalidOperationException($"Uczniowie zostali przypisani do nieistniejących klas: {string.Join("; ", uczniowieZNieistniejacaKlasa)}");
            }
        }

        private void SprawdzaniePrzedmiotowIPlanu()
        {
            // Przedmiot bez przypisanego nauczyciela jest dozwolony.
            // Przedmiot może istnieć jako niezależny byt, nawet jeśli nie jest obecnie prowadzony.
            // Nie narusza to spójności danych i pozwala na późniejsze przypisanie nauczyciela.

            // Sprawdzanie czy są przedmioty.
            if (_daneStartowe.Przedmioty.Count == 0)
            {
                throw new InvalidOperationException("Nie ma przedmiotów");
            }

            // Sprawdzanie unikalnych przedmiotów.
            var zduplikowanePrzedmioty = _daneStartowe.Przedmioty
                .GroupBy(x => x)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (zduplikowanePrzedmioty.Any())
            {
                throw new InvalidOperationException($"Przedmiot został zduplikowany: {string.Join(", ", zduplikowanePrzedmioty)}");
            }

            // Sprawdzanie, czy każde przypisanie przedmiotu ma istniejącego nauczyciela z rolą Nauczyciel.
            var nieprawidlowePrzypisania = _daneStartowe.PrzypiszPrzedmioty
                .Where(p => string.IsNullOrWhiteSpace(p.LoginNauczyciela) ||
                    !_daneStartowe.PrzypisanieRoli.Any(r =>
                        r.Login == p.LoginNauczyciela &&
                        r.Role != null &&
                        r.Role.Contains(NazwyRoli.Nauczyciel)))
                .Select(p => $"{p.NazwaPrzedmiotu}, Login nauczyciela: '{p.LoginNauczyciela}'")
                .ToList();

            if (nieprawidlowePrzypisania.Any())
            {
                throw new InvalidOperationException($"Wykryto nieprawidłowe przypisania przedmiotów. Nauczyciel nie istnieje, nie ma roli Nauczyciel lub login jest pusty: {string.Join("; ", nieprawidlowePrzypisania)}");
            }

            // Sprawdzanie, czy każdy przypisany przedmiot istnieje na liście przedmiotów.
            var nieistniejacePrzedmiotyNaLisciePrzedmiotow = _daneStartowe.PrzypiszPrzedmioty
                .Where(p => !_daneStartowe.Przedmioty.Contains(p.NazwaPrzedmiotu))
                .Select(p => p.NazwaPrzedmiotu)
                .Distinct()
                .ToList();

            if (nieistniejacePrzedmiotyNaLisciePrzedmiotow.Any())
            {
                throw new InvalidOperationException($"Przypisano nauczycieli do przedmiotów, które nie istnieją na liście przedmiotów: {string.Join(", ", nieistniejacePrzedmiotyNaLisciePrzedmiotow)}");
            }

            // Sprawdzanie czy nauczyciel prowadzi przedmiot dokładnie raz.
            var nauczycieleZPowtorzonymiPrzedmiotami = _daneStartowe.PrzypiszPrzedmioty
            .GroupBy(p => new { p.LoginNauczyciela, p.NazwaPrzedmiotu })
            .Where(g => g.Count() > 1)
            .Select(g => $"Login nauczyciela {g.Key.LoginNauczyciela}, Przedmiot {g.Key.NazwaPrzedmiotu}")
            .ToList();

            if (nauczycieleZPowtorzonymiPrzedmiotami.Any())
            {
                throw new InvalidOperationException($"Nauczyciel ma wielokrotnie przypisany ten sam przedmiot: {string.Join(", ", nauczycieleZPowtorzonymiPrzedmiotami)}");
            }

            // Sprawdzanie przedmiotu w planie po nazwie przedmiotu. 
            var nieistniejacePrzedmioty = _daneStartowe.WpisyPlanu
            .Where(w => !_daneStartowe.PrzypiszPrzedmioty.Any(p =>
                p.NazwaPrzedmiotu == w.NazwaPrzedmiotu))
            .Select(w => w.NazwaPrzedmiotu)
            .Distinct()
            .ToList();

            if (nieistniejacePrzedmioty.Any())
            {
                throw new InvalidOperationException($"Przedmioty z planu nie mają przypisania: {string.Join(", ", nieistniejacePrzedmioty)}");
            }

            // Sprawdzanie, czy nauczyciel prowadzący przedmiot w planie ma przypisanie do tego przedmiotu.
            var nieprawidlowiNauczyciele = _daneStartowe.WpisyPlanu
                .Where(w => !_daneStartowe.PrzypiszPrzedmioty.Any(p =>
                    p.NazwaPrzedmiotu == w.NazwaPrzedmiotu &&
                    p.LoginNauczyciela == w.LoginNauczyciela))
                .Select(w => $"Login nauczyciela {w.LoginNauczyciela}, Przedmiot {w.NazwaPrzedmiotu}")
                .Distinct()
                .ToList();

            if (nieprawidlowiNauczyciele.Any())
            {
                throw new InvalidOperationException($"Nauczyciele nie mają przypisania do prowadzenia wskazanych przedmiotów: {string.Join(", ", nieprawidlowiNauczyciele)}");
            }

            // Sprawdzanie, czy klasa wskazana we wpisie planu istnieje na liście klas.
            var wpisyPlanuZNieistniejacaKlasa = _daneStartowe.WpisyPlanu
                .Where(w => !_daneStartowe.Klasy.Any(k =>
                    k.Oznaczenie == w.Oznaczenie &&
                    k.RokRozpoczecia == w.RokRozpoczecia))
                .Select(w => $"Klasa: {w.Oznaczenie} (rok rozpoczęcia: {w.RokRozpoczecia})")
                .Distinct()
                .ToList();

            if (wpisyPlanuZNieistniejacaKlasa.Any())
            {
                throw new InvalidOperationException($"Wpisy planu dotyczą nieistniejących klas: {string.Join("; ", wpisyPlanuZNieistniejacaKlasa)}");
            }
        }
    }
}
