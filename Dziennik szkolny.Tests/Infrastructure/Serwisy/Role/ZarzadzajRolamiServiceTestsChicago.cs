using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.Serwisy;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dziennik_szkolny.Tests.Infrastructure.Serwisy.Role
{
    public class ZarzadzajRolamiServiceTestsChicago : BazaTestowaUzytkownikow
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly RoleManagerZawodny _roleManagerZawodny;
        private readonly PobierajRoleService _pobierajRole;
        private readonly PobierajUprawnieniaRoli _pobierajUprawnienia;
        private readonly JednostkaPracy _jednostkaPracy;
        private readonly PobierajUzytkownikaService _pobierajUzytkownika;

        public ZarzadzajRolamiServiceTestsChicago()
        {
            // Wykorzystujemy kontekst i UserManager z klasy Pomocnicza.
            _roleManager = new RoleManager<IdentityRole>(
                new RoleStore<IdentityRole>(_kontekst),
                new IRoleValidator<IdentityRole>[]
                {
                    new RoleValidator<IdentityRole>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance
            );

            _roleManagerZawodny = new RoleManagerZawodny(
                new RoleStore<IdentityRole>(_kontekst),
                new IRoleValidator<IdentityRole>[]
                {
                    new RoleValidator<IdentityRole>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance
            );

            _pobierajRole = new PobierajRoleService(
                _roleManager,
                _kontekst
            );

            _pobierajUprawnienia = new PobierajUprawnieniaRoli(
                _kontekst,
                _pobierajRole
            );

            _jednostkaPracy = new JednostkaPracy(_kontekst);

            _pobierajUzytkownika = new PobierajUzytkownikaService(
                _userManager,
                _kontekst
            );
        }

        private ZarzadzajRolamiService UtworzSut(RoleManager<IdentityRole>? roleManager = null)
        {
            return new ZarzadzajRolamiService( roleManager ?? _roleManager,new DaneStartowe(), _pobierajUprawnienia,_kontekst, 
                _jednostkaPracy , _pobierajRole, _pobierajUzytkownika, NullLogger<ZarzadzajRolamiService>.Instance);
        }

        // Udana zmiana nazwy roli
        [Fact]
        public async Task ZmienNazweRoli_PoprawnaZmianaRoli_ZwracaTrueNazwaSukcesu()
        {
            // Arrange
            var rola = await DodajRoleAsync("staraNazwa");
            var sut = UtworzSut();

            // Act
            var wynik = await sut.ZmienNazweRoli(rola.Id, "NowaNazwa", rola.Name);

            // Assert
            Assert.True(wynik.Sukces);
            Assert.Equal("Nazwa roli zmieniona pomyślnie.", wynik.Komunikat);

            _kontekst.ChangeTracker.Clear();

            var rolaWBazie = await _kontekst.Roles.AsNoTracking().SingleAsync(x => x.Id == rola.Id);

            Assert.Equal("NowaNazwa", rolaWBazie.Name);
        }

        // Sprawdzanie, czy rola istnieje
        [Fact]
        public async Task DodajRole_SprawdzanieCzyRolaIstnieje_ZwracaFalseIKomunikat()
        {
            // Arrange
            var rola = await DodajRoleAsync("staraNazwa");
            var sut = UtworzSut();

            var istnieje = await _roleManager.RoleExistsAsync(rola.Name);

            Assert.True(istnieje);

            // Act
            var wynik = await sut.DodajRole(rola.Name);
            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert
            Assert.Equal(1, liczbaRol);
            Assert.False(wynik.Sukces);
            Assert.Equal("Rola o takiej nazwie już istnieje.", wynik.Komunikat);
        }

        // Błąd - rola systemowa
        [Fact]
        public async Task UsunRole_BladRolaDoUsunieciaSystemowa_ZwracaFalseIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var dyrektor = await DodajRoleAsync(NazwyRoli.Dyrektor);

            await DodajHierarchieRolAsync(admin.Id, dyrektor.Id);

            var sut = UtworzSut();

            // Act
            var wynik = await sut.UsunRole(dyrektor.Id, admin.Id);
            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert
            Assert.False(wynik.Sukces);
            Assert.Equal("Nie można usunąć roli, która jest systemowa.", wynik.Komunikat);

            Assert.Equal(2, liczbaRol);
        }

        // Błąd - rola należy do hierarchii
        [Fact]
        public async Task UsunRole_BladRolaDoUsunieciaHierarchia_ZwracaFalseIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var dyrektor = await DodajRoleAsync(NazwyRoli.Dyrektor);
            var specjalistaIt = await DodajRoleAsync("Specjalista It");

            await DodajHierarchieRolAsync(admin.Id, dyrektor.Id);
            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);
            await DodajHierarchieRolAsync(dyrektor.Id, specjalistaIt.Id);

            var sut = UtworzSut();

            // Act
            var wynik = await sut.UsunRole(specjalistaIt.Id, admin.Id);
            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert
            Assert.False(wynik.Sukces);
            Assert.Equal("Nie można usunąć roli, ponieważ jest częścią hierarchii zarządzania.", wynik.Komunikat);

            Assert.Equal(3, liczbaRol);
        }

        // Udane usunięcie roli
        [Fact]
        public async Task UsunRole_RolaDoUsuniecia_ZwracaTrueIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var specjalistaIt = await DodajRoleAsync("Specjalista It");

            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);

            var sut = UtworzSut();

            // Act
            var wynik = await sut.UsunRole(specjalistaIt.Id, admin.Id);

            var liczbaRol = await _kontekst.Roles.CountAsync();
            var liczbaAdmin = await _kontekst.Roles.CountAsync(x => x.Name == NazwyRoli.Admin);

            var liczbaPowiazania = await _kontekst.UprawnieniaZarzadzaniaRola.CountAsync();

            // Assert
            Assert.True(wynik.Sukces);
            Assert.Equal("Rola usunięta pomyślnie.", wynik.Komunikat);
            Assert.Equal(1, liczbaRol);
            Assert.Equal(1, liczbaAdmin);
            Assert.Equal(0, liczbaPowiazania);
        }

        // Błąd - RoleManager nie usuwa roli
        [Fact]
        public async Task UsunRole_BladRolaDoUsuniecia_ZwracaFalseIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var specjalistaIt = await DodajRoleAsync("Specjalista It");

            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);

            var sut = UtworzSut(_roleManagerZawodny);

            // Act
            var wynik = await sut.UsunRole(specjalistaIt.Id, admin.Id);

            var liczbaRol = await _kontekst.Roles.CountAsync();
            var liczbaAdmin = await _kontekst.Roles.CountAsync(x => x.Name == NazwyRoli.Admin);

            var liczbaSpecjalistaIt = await _kontekst.Roles.CountAsync(x => x.Name == "Specjalista It");

            var liczbaPowiazania = await _kontekst.UprawnieniaZarzadzaniaRola.CountAsync();

            // Assert
            Assert.False(wynik.Sukces);
            Assert.Equal("Nie udało się usunąć roli.", wynik.Komunikat);
            Assert.Equal(2, liczbaRol);
            Assert.Equal(1, liczbaAdmin);
            Assert.Equal(1, liczbaSpecjalistaIt);
            Assert.Equal(1, liczbaPowiazania);
        }

        [Fact]
        public async Task CzyMozeWidziecIZarzadzacUzytkownikiemAsync_Opcje_SprawdzanieEnum()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var dyrektor = await DodajRoleAsync(NazwyRoli.Dyrektor);
            var specjalistaIt = await DodajRoleAsync("SpecjalistaIt");
            var osobnaRola = await DodajRoleAsync("OsobnaRola");
            var tylkoAdminWidzi = await DodajRoleAsync("TylkoAdminWidzi");

            await DodajHierarchieRolAsync(admin.Id, dyrektor.Id);
            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);
            await DodajHierarchieRolAsync(admin.Id, osobnaRola.Id);
            await DodajHierarchieRolAsync(admin.Id, tylkoAdminWidzi.Id);
            await DodajHierarchieRolAsync(dyrektor.Id, specjalistaIt.Id);

            var adminUzytkownik = await DodajUzytkownika(
                "Admin",
                "email1@email.com",
                "qweQWE123!@#",
                new List<string> { admin.Id }
            );

            var dyrektorUzytkownik = await DodajUzytkownika(
                "Dyrektor",
                "email2@email.com",
                "qweQWE123!@#",
                new List<string> { dyrektor.Id }
            );

            var osobnaRolaUzytkownik = await DodajUzytkownika(
                "OsobnaRola",
                "email3@email.com",
                "qweQWE123!@#",
                new List<string> { specjalistaIt.Id, osobnaRola.Id }
            );

            var tylkoAdmin = await DodajUzytkownika(
                "TylkoAdminWidzi",
                "email4@email.com",
                "qweQWE123!@#",
                new List<string> { tylkoAdminWidzi.Id }
            );

            var nieustajacaRola = await DodajUzytkownika(
                "NieustajacaRola",
                "email5@email.com",
                "qweQWE123!@#",
                new List<string>()
            );

            var adminPrincipal = UtworzClaimsPrincipal(adminUzytkownik, NazwyRoli.Admin);

            var dyrektorPrincipal = UtworzClaimsPrincipal(dyrektorUzytkownik, NazwyRoli.Dyrektor);

            // Act
            var widzenieIZarzadzanie = await _pobierajUprawnienia.CzyMozeWidziecIZarzadzacUzytkownikiemAsync(adminPrincipal, dyrektorUzytkownik.Id);

            var widzenie = await _pobierajUprawnienia.CzyMozeWidziecIZarzadzacUzytkownikiemAsync( dyrektorPrincipal, osobnaRolaUzytkownik.Id);

            var brakUprawnien = await _pobierajUprawnienia.CzyMozeWidziecIZarzadzacUzytkownikiemAsync(dyrektorPrincipal, tylkoAdmin.Id);

            var brakRoli = await _pobierajUprawnienia.CzyMozeWidziecIZarzadzacUzytkownikiemAsync(dyrektorPrincipal, nieustajacaRola.Id);

            // Assert
            Assert.Equal(WidzenieIZarzadzanie.Zarzadzanie, widzenieIZarzadzanie);

            Assert.Equal(WidzenieIZarzadzanie.TylkoWidzenie, widzenie);

            Assert.Equal(WidzenieIZarzadzanie.Brak, brakUprawnien);

            Assert.Equal(WidzenieIZarzadzanie.Brak, brakRoli);
        }
    }
}
