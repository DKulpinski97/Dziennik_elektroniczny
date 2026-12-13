using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Dziennik_szkolny.Application.Interfejsy.Role
{
    public interface IPobierajRole
    {
        Task<bool> CzyIstniejaRoleAsync(List<string> idRoli);
        Task<bool> CzyIstniejeRolaOTakiejNazwieAsync(string NazwaRoli);
        Task<IdentityRole?> PobierzRolePoIdAsync(string idRoli);
        Task<IdentityRole?> PobierzRolePoNazwieAsync(string nazwa);
        Task<string?> PobierzIdRoliPoNazwieAsync(string nazwaRoli);
        Task<List<string>> PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(string idUzytkownika);
        Task<List<string>> PobierzNazwyRolSprawdzanegoUzytkownikaAsync(string idUzytkownika);

    }
}
