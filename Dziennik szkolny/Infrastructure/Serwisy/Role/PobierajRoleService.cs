using Dziennik_szkolny.Application.Interfejsy.Role;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dziennik_szkolny.Infrastructure.Serwisy.Role
{
    public class PobierajRoleService : IPobierajRole

    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _context;
        public PobierajRoleService(RoleManager<IdentityRole> roleManager, AppDbContext context)
        {
            _roleManager = roleManager;
            _context = context;
        }
        
        public async Task<bool> CzyIstniejaRoleAsync(List<string> idRoli)
        {
            if (idRoli == null || idRoli.Count == 0)
                return false;

            int liczbaIstniejacych = await _roleManager.Roles.CountAsync(rola => idRoli.Contains(rola.Id));

            return liczbaIstniejacych == idRoli.Distinct().Count();
        }
        public async Task<IdentityRole?> PobierzRolePoIdAsync(string idRoli)
        {
            return await _roleManager.FindByIdAsync(idRoli);
        }
        public async Task<IdentityRole?> PobierzRolePoNazwieAsync(string nazwa)
        {
            return await _roleManager.FindByNameAsync(nazwa);
        }
        public async Task<string?> PobierzIdRoliPoNazwieAsync(string nazwaRoli)
        {
            var rola = await _roleManager.FindByNameAsync(nazwaRoli);

            return rola?.Id;
        }
        public Task<List<string>> PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(string idUzytkownika)
        {
            return PobierzRoleIdLubNazweUzytkownikaPoIdUzytkownikaAsync(
                idUzytkownika, true);
        }
        public Task<List<string>> PobierzNazwyRolSprawdzanegoUzytkownikaAsync(string idUzytkownika)
        {
            return PobierzRoleIdLubNazweUzytkownikaPoIdUzytkownikaAsync(
                idUzytkownika, false);
        }

        // Metoda bazowa
        private async Task<List<string>> PobierzRoleIdLubNazweUzytkownikaPoIdUzytkownikaAsync(
            string idUzytkownika,
            bool pobierzId)
        {
            var query = _context.UserRoles
                .Where(ur => ur.UserId == idUzytkownika)
                .Join(
                _context.Roles,
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => new { r.Id, r.Name }
                );

            return pobierzId
                ? await query.Select(r => r.Id).ToListAsync()
                : await query.Select(r => r.Name).ToListAsync();
        }
        public async Task<bool> CzyIstniejeRolaOTakiejNazwieAsync(string NazwaRoli)
        {
            return await _roleManager.FindByNameAsync(NazwaRoli) != null;
        }
    }

}
