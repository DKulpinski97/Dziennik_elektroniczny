using Dziennik_szkolny.Application.Interfejsy;
using Dziennik_szkolny.Application.Interfejsy.DaneStartowe;
using Dziennik_szkolny.Domain.KlasyPomocnicze;
using Microsoft.Extensions.Options;

namespace Dziennik_szkolny.Infrastructure.DaneStartowe.Serwisy
{
    public class DodajDaneStartowe : IDodajDaneStartowe
    {
        private readonly DodajRoleStartowe _dodajRoleStartowe;
        private readonly DodajLoginyStartowe _dodajLoginyStartowe;
        private readonly PrzypiszRoleStartowe _przypiszRoleStartowe;
        private readonly PrzypiszInformacjeStartowe _przypiszInformacjeStartowe;
        private readonly DodajUprawnieniaZarzadzaniaRoli _przypiszUprawnieniaZarzadzaniaRoli;
        private readonly DodajKlasyStartowe _dodajKlasyStartowe;
        private readonly DodajUczniowStartowych _dodajUczniowStartowych;
        private readonly DodajPrzedmiotyStartowe _dodajPrzedmiotyStartowe;
        private readonly DodajPrzypisaniePrzedmioty _dodajPrzypisaniePrzedmiot;
        private readonly DodajWpisPlanu _dodajWpisPlanu;
        private readonly IJednostkaPracy _jednostkaPracy;

        public DodajDaneStartowe(
            DodajRoleStartowe dodajRoleStartowe,
            DodajLoginyStartowe dodajLoginyStartowe,
            PrzypiszRoleStartowe przypiszRoleStartowe,
            PrzypiszInformacjeStartowe przypiszInformacjeStartowe,
            DodajUprawnieniaZarzadzaniaRoli przypiszUprawnieniaZarzadzaniaRoli,
            DodajKlasyStartowe dodajKlasyStartowe,
            DodajUczniowStartowych dodajUczniowStartowych,
            DodajPrzedmiotyStartowe dodajPrzedmiotyStartowe,
            DodajPrzypisaniePrzedmioty dodajPrzypisaniePrzedmiot,
            DodajWpisPlanu dodajWpisPlanu,
            IJednostkaPracy jednostkaPracy)
        {
            _dodajRoleStartowe = dodajRoleStartowe;
            _dodajLoginyStartowe = dodajLoginyStartowe;
            _przypiszRoleStartowe = przypiszRoleStartowe;
            _przypiszInformacjeStartowe = przypiszInformacjeStartowe;
            _przypiszUprawnieniaZarzadzaniaRoli = przypiszUprawnieniaZarzadzaniaRoli;
            _dodajKlasyStartowe = dodajKlasyStartowe;
            _dodajUczniowStartowych = dodajUczniowStartowych;
            _dodajPrzedmiotyStartowe = dodajPrzedmiotyStartowe;
            _dodajPrzypisaniePrzedmiot = dodajPrzypisaniePrzedmiot;
            _dodajWpisPlanu = dodajWpisPlanu;
            _jednostkaPracy = jednostkaPracy;
        }

        public async Task DodajDaneStartoweAsync(bool development, IOptions<SuperAdminOptions>? daneSuperAdmin)
        {
            await _jednostkaPracy.RozpocznijTransakcjeAsync();
            try
            {
                await _dodajRoleStartowe.DodajRoleStartoweAsync();

                await _przypiszUprawnieniaZarzadzaniaRoli.DodajUprawnieniaZarzadzaniaRoliAsync();

                if (!development)
                {
                    if (daneSuperAdmin == null)
                    {
                        throw new ArgumentNullException(nameof(daneSuperAdmin), "Dane super admina nie mogą być puste w środowisku produkcyjnym.");
                    }
                    await _dodajLoginyStartowe.DodajWylacznieSuperAdmin(daneSuperAdmin);

                    await _przypiszRoleStartowe.PrzypiszWylacznieSuperAdmin(daneSuperAdmin.Value.Login);
                }
                else
                {
                    await _dodajLoginyStartowe.DodajLoginyStartoweAsync();

                    await _przypiszRoleStartowe.PrzypiszRoleStartoweAsync();

                    var tlumaczeniaLoginyNaIdUrzytkownika = await _przypiszInformacjeStartowe.PobierzIPrzygotujSlownikTlumaczenAsync();
                    await _przypiszInformacjeStartowe.PrześlijDaneNaBaze(tlumaczeniaLoginyNaIdUrzytkownika);

                    await _dodajKlasyStartowe.PrześlijDaneNaBaze(tlumaczeniaLoginyNaIdUrzytkownika);

                    var tlumaczeniaKlasyNaIdKlasy = await _dodajUczniowStartowych.PobierzIPrzygotujSlownikTlumaczenAsync();
                    await _dodajUczniowStartowych.PrzeslijUczniowStartowych(tlumaczeniaLoginyNaIdUrzytkownika, tlumaczeniaKlasyNaIdKlasy);

                    await _dodajPrzedmiotyStartowe.DodajPrzedmiotyStartoweAsync();

                    var tlumaczeniaPrzedmiotNaIdPrzedmiotu = await _dodajPrzypisaniePrzedmiot.PobierzIPrzygotujSlownikTlumaczenAsync();
                    await _dodajPrzypisaniePrzedmiot.PrześlijDaneNaBaze(tlumaczeniaLoginyNaIdUrzytkownika, tlumaczeniaPrzedmiotNaIdPrzedmiotu);

                    await _dodajWpisPlanu.PrześlijDaneNaBaze(tlumaczeniaLoginyNaIdUrzytkownika, tlumaczeniaKlasyNaIdKlasy, tlumaczeniaPrzedmiotNaIdPrzedmiotu);
                }
                await _jednostkaPracy.ZatwierdzAsync();
            }
            catch (Exception ex)
            {
                try
                {
                    await _jednostkaPracy.CofnijAsync();
                }
                catch (Exception rollbackEx)
                {
                    throw new InvalidOperationException("Błąd serwera podczas wycofywania danych startowych.", new AggregateException(ex, rollbackEx));
                }

                throw new InvalidOperationException($"Wystąpił błąd podczas dodawania danych startowych: {ex.Message}", ex);
            }
        }
    }
}
