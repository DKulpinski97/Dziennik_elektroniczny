using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Application.Modele;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik
{

    public class WeryfikacjaDanychLogowaniaService : IWeryfikacjaDanychLogowania
    {
        private readonly UserManager<LoginUzytkownika> _userManager;
        public WeryfikacjaDanychLogowaniaService(UserManager<LoginUzytkownika> userManager)
        {
            _userManager = userManager;
        }
        public async Task<bool> CzyIstniejeLoginAsync(string login)
        {
            var znormalizowanyLogin = _userManager.NormalizeName(login);


            bool istnieje = await _userManager.Users.AnyAsync(x => x.NormalizedUserName == znormalizowanyLogin);
            return istnieje;
        }

        public Task<bool> CzyIstniejeEmailAsync(string email)
        {
            return CzyEmailZajetyAsync(email, null);
        }

        public Task<bool> CzyIstniejeInnyEmailAsync(string email, string idUzytkownika)
        {
            return CzyEmailZajetyAsync(email, idUzytkownika);
        }

        private Task<bool> CzyEmailZajetyAsync(string email, string? pomijaneIdUzytkownika)
        {
            var znormalizowanyEmail = _userManager.NormalizeEmail(email);

            return _userManager.Users.AnyAsync(x =>
                x.NormalizedEmail == znormalizowanyEmail &&
                (pomijaneIdUzytkownika == null || x.Id != pomijaneIdUzytkownika));
        }

        public async Task<bool> CzyIstniejeInnyLoginAsync(string login, string idUzytkownika)
        {
            var znormalizowanyLogin = _userManager.NormalizeName(login);
            return await _userManager.Users.AnyAsync(x => x.NormalizedUserName == znormalizowanyLogin && x.Id != idUzytkownika);
        }

        public async Task<DateTimeOffset?> PobranieDoKiedyBlokadaAsync(string login)
        {
            var user = await _userManager.FindByNameAsync(login);
            if (user == null)
            {
                return null;
            }
            var lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
            return lockoutEnd;    
        }
    }
}
