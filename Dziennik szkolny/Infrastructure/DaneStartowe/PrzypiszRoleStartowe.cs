using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Microsoft.AspNetCore.Identity;

namespace Dziennik_szkolny.Infrastructure.DaneStartowe
{
    public class PrzypiszRoleStartowe
    {
        private readonly UserManager<LoginUzytkownika> _userManager;
        private readonly DaneStartowe _daneStartowe;

        public PrzypiszRoleStartowe(UserManager<LoginUzytkownika> userManager, DaneStartowe daneStartowe)
        {
            _userManager = userManager;
            _daneStartowe = daneStartowe;
        }
        public async Task PrzypiszRoleStartoweAsync()
        {

            //przypisuje role do użytkownika
            for (var i = 0; i < _daneStartowe.PrzypisanieRoli.Count; i++)
            {
                var nazwyRoli = _daneStartowe.PrzypisanieRoli[i];
                var uzytkownikLogin = _daneStartowe.Loginy[i].Login;

                await PrzypiszRoleDoUzytkownika(uzytkownikLogin, nazwyRoli);
            }
        }
        public async Task PrzypiszWylacznieSuperAdmin(string superAdminLogin)
        {
            await PrzypiszRoleDoUzytkownika(superAdminLogin, new List<string> { NazwyRoli.SuperAdmin });
        }
        private async Task PrzypiszRoleDoUzytkownika(string loginUzytkownika, List<string> nazwyRoli)
        {
            var uzytkownik = await _userManager.FindByNameAsync(loginUzytkownika);

            if (uzytkownik == null)
            {
                return;
            }
            foreach (var PojedynczaRola in nazwyRoli)
            {
                bool posiadaRole = await _userManager.IsInRoleAsync(uzytkownik, PojedynczaRola);

                if (!posiadaRole)
                {
                    await _userManager.AddToRoleAsync(uzytkownik, PojedynczaRola);
                }
            }
        }
    }
}
