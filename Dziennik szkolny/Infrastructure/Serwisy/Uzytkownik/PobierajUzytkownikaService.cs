using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik
{
    public class PobierajUzytkownikaService : IPobierajUzytkownika
    {
        readonly private UserManager<LoginUzytkownika> _userManager;
        readonly private AppDbContext _dbContext;
        public PobierajUzytkownikaService(UserManager<LoginUzytkownika> userManager, AppDbContext dbContext)
        {
            _userManager = userManager;
            _dbContext = dbContext;
        }
        public async Task<bool> CzyIstniejaUzytkownicyAsync()
        {
            return await _userManager.Users.AnyAsync();
        }
        public async Task<LoginUzytkownika> PobierzUzytkownikaPoLoginieAsync(string login)
        {
            return await _userManager.FindByNameAsync(login);
        }
        public async Task<InformacjeUzytkownik> PobierzInformacjeUzytkownikaPoIdLoginu(string IdUzytkownika)
        {
            return await _dbContext.InformacjeUzytkownik.FirstOrDefaultAsync(x => x.IdUzytkownika == IdUzytkownika);
        }
        public async Task<(string? imie, string? nazwisko)> PobierzImieINazwiskoPoIdUzytkownikaAsync(string IdUzytkownika)
        {
            var informacjeUzytkownik = await _dbContext.InformacjeUzytkownik.Where(x => x.IdUzytkownika == IdUzytkownika).Select(x => new { x.Imie, x.Nazwisko }).FirstOrDefaultAsync();
            if (informacjeUzytkownik != null)
            {
                return (informacjeUzytkownik.Imie, informacjeUzytkownik.Nazwisko);
            }
            return (null, null);
        }

        public async Task<List<LoginUzytkownika>> PobierzWszystkichUzytkownikow()
        {
            return await _userManager.Users.ToListAsync();
        }
        public async Task<List<InformacjeUzytkownik>> PobierzUzytkownikowImieINazwiskoIIDPoLiscieID(List<string> idUzytkownikow)
        {
         return await _dbContext.InformacjeUzytkownik
        .Where(x => idUzytkownikow.Contains(x.IdUzytkownika))
        .Select(x => new InformacjeUzytkownik
        {
            IdUzytkownika = x.IdUzytkownika,
            Imie = x.Imie,
            Nazwisko = x.Nazwisko
        })
        .ToListAsync();
        }
        public async Task<LoginUzytkownika> PobierzUzytkownikaPoIDAsync(string IdUzytkownika)
        {
            return await _userManager.FindByIdAsync(IdUzytkownika);
        }
       
        private async Task<List<UzytkownikZRolamiDto>> PobierzUzytkownikowAsync(List<string> wartosci,bool szukajPoId)
        {
            var roleUzytkownikow = await (
                from ur in _dbContext.UserRoles
                join r in _dbContext.Roles on ur.RoleId equals r.Id
                join u in _dbContext.Users on ur.UserId equals u.Id
                where szukajPoId
                    ? wartosci.Contains(r.Id)
                    : wartosci.Contains(r.Name)
                select new
                {
                    u.Id,
                    Login = u.UserName,
                    NazwaRoli = r.Name
                }).ToListAsync();

            return roleUzytkownikow
                .GroupBy(x => new { x.Id, x.Login })
                .Select(g => new UzytkownikZRolamiDto
                {
                    Id = g.Key.Id,
                    Login = g.Key.Login,
                    Role = g.Select(x => x.NazwaRoli).Distinct().ToList()
                })
                .ToList();
        }

        public Task<List<UzytkownikZRolamiDto>> PobierzUzytkownikowPoIdRolAsync(
            List<string> idRol)
        {
            return PobierzUzytkownikowAsync(idRol, true);
        }

        public Task<List<UzytkownikZRolamiDto>> PobierzUzytkownikowPoNazwachRolAsync(
            List<string> nazwyRoli)
        {
            return PobierzUzytkownikowAsync(nazwyRoli, false);
        }

        public async Task<bool> SprawdzCzyInformacjeUzytkownikaIstniejaPoIdUzytkownikaAsync(string idUzytkownika)
        {
            bool istnieje = await _dbContext.InformacjeUzytkownik.AnyAsync(x => x.IdUzytkownika == idUzytkownika);
            return istnieje;

        }
        public async Task<bool> CzyPeselIstniejeAsync(string pesel)
        {
            return await _dbContext.InformacjeUzytkownik.AnyAsync(x => x.Pesel == pesel);
        }
        public async Task<bool> CzyIstniejeInnyUzytkownikOTymPeseluAsync(string pesel, string idUzytkownika)
        {
            return await _dbContext.InformacjeUzytkownik.AnyAsync(x => x.Pesel == pesel && x.IdUzytkownika != idUzytkownika);
        }
        public async Task<bool> CzyUzytkownikJestOpiekunemAsync(string idUzytkownika)
        {
            return await _dbContext.Uczniowie.AnyAsync(x => x.IdOpiekun1 == idUzytkownika || x.IdOpiekun2 == idUzytkownika);
        }
        public async Task<bool> CzyUzytkownikProwadziPrzedmiotAsync(string idUzytkownika)
        {
            return await _dbContext.PrzypisanePrzedmioty.AnyAsync(p => p.IdNauczyciela == idUzytkownika);
        }
        public async Task<bool> CzyUzytkownikJestWychowawcaAsync(string idUzytkownika)
        {
            return await _dbContext.Klasa.AnyAsync(w => w.IdWychowawcy == idUzytkownika);
        }
        public async Task<bool> SprawdzCzyJestUzytkownikKtoryPosiadaTylkoTaRoleAsync(string idRoli)
        {
            return await _dbContext.UserRoles.AnyAsync(ur => ur.RoleId == idRoli
            && !_dbContext.UserRoles.Any(ur2 => ur2.UserId == ur.UserId && ur2.RoleId != idRoli));
        }
    }
}