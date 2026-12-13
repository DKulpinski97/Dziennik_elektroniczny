using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Dziennik_szkolny.Domain.reguly;
using System.Security.Claims;

namespace Dziennik_szkolny.Application.Interfejsy.Role
{
    public interface IPobierajUprawnieniaRoli
    {
        Task<WidzenieIZarzadzanie> CzyMozeWidziecIZarzadzacUzytkownikiemAsync(ClaimsPrincipal user, string idUzytkownika);
        Task<(bool CzyMoze, string Komunikat)> CzyMozeZarzadzacRolaAsync(ClaimsPrincipal user, string idRoli);
        Task<bool> CzyRolaMaPowiazaniaPozaAdminemAsync(string idRoli, string idAdmina);
        Task<List<DaneRoli>> PobierzRoleZarzadzanePrzezUzytkownikaAsync(ClaimsPrincipal user);
        Task<List<string>> PobierzIdRolKtorymiMozeZarzadzacAsync(ClaimsPrincipal user);

    }
}
