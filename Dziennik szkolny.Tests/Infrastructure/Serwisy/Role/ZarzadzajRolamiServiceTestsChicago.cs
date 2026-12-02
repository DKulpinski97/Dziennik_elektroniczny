using Dziennik_szkolny.Application.Interfejsy;
using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Domain;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Infrastructure;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.Infrastructure.Serwisy;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Dziennik_szkolny.Tests.Infrastructure.Serwisy.Role
{
    public class ZarzadzajRolamiServiceTestsChicago : IDisposable
    {
        private readonly SqliteConnection _polaczenie;
        private readonly AppDbContext _kontekst;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly RoleManagerZawodny _roleManagerZawodny;
        private readonly UserManager<LoginUzytkownika> _userManager;

        private readonly PobierajRoleService _pobierajRole;
        private readonly PobierajUprawnieniaRoli _pobierajUprawnienia;
        private readonly JednostkaPracy _jednostkaPracy;
        private readonly PobierajUzytkownikaService _pobierajUzytkownika;
        public ZarzadzajRolamiServiceTestsChicago()
        {
            _polaczenie = new SqliteConnection("DataSource=:memory:");
            _polaczenie.Open();

            var opcje = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_polaczenie)
                .UseLazyLoadingProxies()
                .Options;

            _kontekst = new AppDbContext(opcje);
            _kontekst.Database.EnsureCreated();

            var roleStore = new RoleStore<IdentityRole>(_kontekst);

            _roleManager = new RoleManager<IdentityRole>(
                roleStore,
                new IRoleValidator<IdentityRole>[]
                {
                new RoleValidator<IdentityRole>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance
            );
            _roleManagerZawodny = new RoleManagerZawodny(
                roleStore,
                new IRoleValidator<IdentityRole>[]
                {
                new RoleValidator<IdentityRole>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance
            );

            var userStore = new UserStore<LoginUzytkownika>(_kontekst);

            _userManager = new UserManager<LoginUzytkownika>(
                userStore,
                Options.Create(new IdentityOptions
                {
                    Password =
                {
                    RequiredLength = 8,
                    RequireDigit = true,
                    RequireLowercase = true,
                    RequireUppercase = true,
                    RequireNonAlphanumeric = true
                }
                }),
                new PasswordHasher<LoginUzytkownika>(),
                new IUserValidator<LoginUzytkownika>[]
                {
                new UserValidator<LoginUzytkownika>()
                },
                new IPasswordValidator<LoginUzytkownika>[]
                {
                new PasswordValidator<LoginUzytkownika>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null,
                NullLogger<UserManager<LoginUzytkownika>>.Instance
            );

            _pobierajRole = new PobierajRoleService(_roleManager, _kontekst);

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
        //Udana zmiana nazwy roli
        [Fact]
        public async Task ZmienNazweRoli_PoprawnaZmianaRoli_ZwracaTrueNazwaSukcesu()
        {
            //Arrange
            // Dodanie roli do bazy
           var rola = await DodajRoleAsync("staraNazwa");

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

            // Act
            var wynik = await sut.ZmienNazweRoli(rola.Id, "NowaNazwa", rola.Name);

            // Assert
            Assert.True(wynik.Sukces);
            Assert.Equal("Nazwa roli zmieniona pomyślnie.", wynik.Komunikat);

            _kontekst.ChangeTracker.Clear();

            var rolaWBazie = await _kontekst.Roles.AsNoTracking().SingleAsync(x => x.Id == rola.Id);

            Assert.Equal("NowaNazwa", rolaWBazie.Name);
        }

        //sprawdzanie czy rola istnieje
        [Fact]
        public async Task DodajRole_SprawdzanieCzyRolaIstnieje_ZwracaFalseIKomunikat()
        {   //Arrange
            // Dodanie roli do bazy
            var rola = await DodajRoleAsync("staraNazwa");

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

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

        //Rola usunięta, błąd rola Systemowa
        [Fact]
        public async Task UsunRole_BladRolaDoUsunieciaSystemowa_ZwracaFalseIKomunikat()
        {

            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var dyrektor = await DodajRoleAsync(NazwyRoli.Dyrektor);
            //Scena z samym linkiem admin -> dyrektor gwarantuje, że odmowa wynika wyłącznie z warunku „systemowa”, a nie z hierarchii, nawet gdyby ktoś kiedyś zmienił kolejność sprawdzeń w UsunRole.
            await DodajHierarchieRolAsync(admin.Id, dyrektor.Id);

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

            // Act
            var wynik = await sut.UsunRole(dyrektor.Id, admin.Id);

            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert
            Assert.False(wynik.Sukces);
            Assert.Equal("Nie można usunąć roli, która jest systemowa.", wynik.Komunikat);
            Assert.Equal(2, liczbaRol);
        }

        //Rola usunięta, błąd hierarcha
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

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

            // Act
            var wynik = await sut.UsunRole(specjalistaIt.Id, admin.Id);

            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert
            Assert.False(wynik.Sukces);
            Assert.Equal("Nie można usunąć roli, ponieważ jest częścią hierarchii zarządzania.", wynik.Komunikat);

            Assert.Equal(3, liczbaRol);
        }

        //Rola usunięta
        [Fact]
        public async Task UsunRole_RolaDoUsuniecia_ZwracaTrueIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var specjalistaIt = await DodajRoleAsync("Specjalista It");

            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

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
        //Błąd rola do usunięcia, błąd w RoleManagerze nie udane usuniecie roli
        [Fact]
        public async Task UsunRole_BladRolaDoUsuniecia_ZwracaFalseIKomunikat()
        {
            // Arrange
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var specjalistaIt = await DodajRoleAsync("Specjalista It");

            await DodajHierarchieRolAsync(admin.Id, specjalistaIt.Id);

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManagerZawodny, new DaneStartowe(), _pobierajUprawnienia, _kontekst,
                 _jednostkaPracy, _pobierajRole, _pobierajUzytkownika);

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

        public void Dispose()
        {
            _kontekst.Dispose();
            _polaczenie.Dispose();
        }

        private async Task<IdentityRole> DodajRoleAsync(string nazwa)
        {
            var rola = new IdentityRole
            {
                Name = nazwa,
                NormalizedName = nazwa.ToUpperInvariant()
            };
            _kontekst.Roles.Add(rola);
            await _kontekst.SaveChangesAsync();
            return rola;
        }

        private async Task DodajHierarchieRolAsync(string idZarzadzajace,string idZarzadzane)
        {
            _kontekst.UprawnieniaZarzadzaniaRola.Add(new UprawnienieZarzadzaniaRola
            {
                RolaZarzadzajacaId = idZarzadzajace,
                RolaZarzadzanaId = idZarzadzane
            });
            await _kontekst.SaveChangesAsync();
        }
    }
}
