using Dziennik_szkolny.Domain.KlasyPomocnicze;
using Dziennik_szkolny.Infrastructure.DaneStartowe.ObiektyTransferuDanych;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Dziennik_szkolny.Infrastructure.DaneStartowe
{
    public class DodajLoginyStartowe
    {
        private readonly UserManager<LoginUzytkownika> _userManager;
        private readonly DaneStartowe _daneStartowe;

        public DodajLoginyStartowe(
            UserManager<LoginUzytkownika> userManager, DaneStartowe daneStartowe)
        {
            _userManager = userManager;
            _daneStartowe = daneStartowe;
        }

        public async Task DodajLoginyStartoweAsync()
        {

            foreach (var dane in _daneStartowe.Loginy)
            {

                var istnieje = await _userManager.FindByNameAsync(dane.Login);

                if (istnieje != null)
                {
                    continue;
                }

                await DodajKonto(dane.Login, dane.Email, dane.Haslo);
            }
        }
        public async Task DodajWylacznieSuperAdmin(IOptions<SuperAdminOptions> daneSuperAdmin)
        {
            await DodajKonto(daneSuperAdmin.Value.Login, daneSuperAdmin.Value.Email, daneSuperAdmin.Value.Haslo);
        }
        private async Task DodajKonto(string login, string email, string haslo)
        {
            var dto = new DTOLogin(login, email, haslo);

            var nowyLogin = dto.DoEncja();

            var wynik = await _userManager.CreateAsync(nowyLogin, haslo);

            if (!wynik.Succeeded)
            {
                var bledy = string.Join("; ", wynik.Errors.Select(x => $"{x.Code}: {x.Description}"));
                throw new InvalidOperationException($"Nie udało się utworzyć użytkownika '{dto.Login}'. " + $"Błędy: {bledy}");
            }
        }
    }
}