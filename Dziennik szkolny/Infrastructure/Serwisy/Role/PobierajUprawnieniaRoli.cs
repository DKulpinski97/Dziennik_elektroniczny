using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Dziennik_szkolny.Domain.reguly;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace Dziennik_szkolny.Infrastructure.Serwisy.Role
{
    public class PobierajUprawnieniaRoli : IPobierajUprawnieniaRoli
    {
        private readonly AppDbContext _context;
        private readonly IPobierajRole _pobierajRole;

        public PobierajUprawnieniaRoli(
            AppDbContext context,
            IPobierajRole pobierajRole)
        {
            _context = context;
            _pobierajRole = pobierajRole;
        }

        public async Task<List<string>> PobierzIdRolKtorymiMozeZarzadzacAsync(ClaimsPrincipal user)
        {
            var roleUzytkownika = await _pobierajRole.PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(user.FindFirstValue(ClaimTypes.NameIdentifier));

            return await _context.UprawnieniaZarzadzaniaRola
                .Where(x => roleUzytkownika.Contains(x.RolaZarzadzajacaId))
                .Select(x => x.RolaZarzadzanaId)
                .Distinct()
                .ToListAsync();
        }

        public async Task<List<DaneRoli>> PobierzRoleZarzadzanePrzezUzytkownikaAsync(ClaimsPrincipal user)
        {
            var idRolDoZarzadzania =await PobierzIdRolKtorymiMozeZarzadzacAsync(user);

            return await _context.Roles
                .Where(x => idRolDoZarzadzania.Contains(x.Id))
                .OrderBy(x => x.Name)
                .Select(x => new DaneRoli
                {
                    Id = x.Id,
                    Nazwa = x.Name
                })
                .ToListAsync();
        }
        public async Task<WidzenieIZarzadzanie> CzyMozeWidziecIZarzadzacUzytkownikiemAsync(ClaimsPrincipal user, string idUzytkownika)
        {
            var (roleDoZarzadzania, roleUzytkownika) = await PobierzRoleUzytkownikaIZarzadzane(user, idUzytkownika);
            if (roleUzytkownika.Count == 0)
            {
                return WidzenieIZarzadzanie.Brak;
            }
            if (roleUzytkownika.All(x => roleDoZarzadzania.Contains(x)))
            {
                return WidzenieIZarzadzanie.Zarzadzanie;
            }
            if (roleUzytkownika.Any(x => roleDoZarzadzania.Contains(x)))
            {
                return WidzenieIZarzadzanie.TylkoWidzenie;
            }
            return WidzenieIZarzadzanie.Brak;
        }
        public async Task<(bool CzyMoze, string Komunikat)> CzyMozeZarzadzacRolaAsync(ClaimsPrincipal user, string idRoli)
        {

            var listaIdZarzadzanychRol = await PobierzIdRolKtorymiMozeZarzadzacAsync(user);

            if (listaIdZarzadzanychRol.Count == 0)
            {
                return (false, "Brak zarządzanych ról");
            }

            return listaIdZarzadzanychRol.Contains(idRoli)
                ? (true, "Może zarządzać")
                : (false, "Nie może zarządzać");
        }

        public async Task<bool> CzyRolaMaPowiazaniaPozaAdminemAsync(string idRoli, string idAdmina)
        {
            return await _context.UprawnieniaZarzadzaniaRola.AnyAsync(x => x.RolaZarzadzajacaId == idRoli || (x.RolaZarzadzanaId == idRoli && x.RolaZarzadzajacaId != idAdmina));
        }

        private async Task<(List<string> roleDoZarzadzania, List<string> roleUzytkownika)> PobierzRoleUzytkownikaIZarzadzane(ClaimsPrincipal user, string idUzytkownika)
        {

            var idRolUzytkownika =await _pobierajRole.PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(idUzytkownika);

            var idRolDoZarzadzania =await PobierzIdRolKtorymiMozeZarzadzacAsync(user);

            return (idRolDoZarzadzania, idRolUzytkownika);
        }
    }
}
