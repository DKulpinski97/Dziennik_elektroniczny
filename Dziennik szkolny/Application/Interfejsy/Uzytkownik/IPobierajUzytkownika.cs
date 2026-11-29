using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Microsoft.EntityFrameworkCore;

namespace Dziennik_szkolny.Application.Interfejsy.Uzytkownik
{
    public interface IPobierajUzytkownika
    {
        Task<bool> CzyIstniejaUzytkownicyAsync();
        Task<LoginUzytkownika> PobierzUzytkownikaPoLoginieAsync(string login);
        Task<List<LoginUzytkownika>> PobierzWszystkichUzytkownikow();
        Task<List<InformacjeUzytkownik>> PobierzUzytkownikowImieINazwiskoIIDPoLiscieID(List<string> idUzytkownikow);
        Task<InformacjeUzytkownik> PobierzInformacjeUzytkownikaPoIdLoginu(string IdUzytkownika);
        Task<(string? imie, string? nazwisko)> PobierzImieINazwiskoPoIdUzytkownikaAsync(string IdUzytkownika);
        Task<LoginUzytkownika> PobierzUzytkownikaPoIDAsync(string IdUzytkownika);
        Task<List<UzytkownikZRolamiDto>> PobierzUzytkownikowPoIdRolAsync(List<string> idRol);
        Task<List<UzytkownikZRolamiDto>> PobierzUzytkownikowPoNazwachRolAsync(List<string> nazwyRoli);
        Task<bool> SprawdzCzyInformacjeUzytkownikaIstniejaPoIdUzytkownikaAsync(string idUzytkownika);
        Task<bool> CzyPeselIstniejeAsync(string pesel);
        Task<bool> CzyIstniejeInnyUzytkownikOTymPeseluAsync(string pesel, string idUzytkownika);
        Task<bool> CzyUzytkownikJestOpiekunemAsync(string idUzytkownika);
        Task<bool> CzyUzytkownikProwadziPrzedmiotAsync(string idUzytkownika);
        Task<bool> CzyUzytkownikJestWychowawcaAsync(string idUzytkownika);
        Task<bool> SprawdzCzyJestUzytkownikKtoryPosiadaTylkoTaRoleAsync(string idRoli);
    }
}
