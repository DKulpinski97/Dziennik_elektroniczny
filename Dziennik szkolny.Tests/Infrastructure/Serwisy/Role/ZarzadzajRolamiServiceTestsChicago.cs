using Dziennik_szkolny.Application.Interfejsy;
using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Infrastructure;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Dziennik_szkolny.Tests.Infrastructure.Serwisy.Role
{
    public class ZarzadzajRolamiServiceTestsChicago : IDisposable
    {
        private readonly SqliteConnection _polaczenie;
        private readonly AppDbContext _kontekst;
        private readonly RoleManager<IdentityRole> _roleManager;

        private readonly Mock<IPobierajUprawnieniaRoli> _mockUprawnien = new();
        private readonly Mock<IJednostkaPracy> _jednostkaPracy = new();
        private readonly Mock<IPobierajRole> _pobierajRole = new();
        private readonly Mock<IPobierajUzytkownika> _pobierajUzytkownika = new();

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
        }
        //Udana zmiana nazwy roli
        [Fact]
        public async Task ZmienNazweRoli_PoprawnaZmianaRoli_ZwracaTrueNazwaSukcesu()
        {
            // Arrange
           
            // Dodanie roli do bazy
            var rola = new IdentityRole
            {
                Id = "rola1",
                Name = "StaraNazwa",
                NormalizedName = "STARANAZWA"
            };

            _kontekst.Roles.Add(rola);
            await _kontekst.SaveChangesAsync();

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _mockUprawnien.Object, null, 
                _jednostkaPracy.Object, _pobierajRole.Object, _pobierajUzytkownika.Object);

            // Act
            var wynik = await sut.ZmienNazweRoli("rola1", "NowaNazwa", "StaraNazwa");

            // Assert
            Assert.True(wynik.Sukces);
            Assert.Equal("Nazwa roli zmieniona pomyślnie.", wynik.Komunikat);

            _kontekst.ChangeTracker.Clear();

            var rolaWBazie = await _kontekst.Roles.AsNoTracking().SingleAsync(x => x.Id == "rola1");

            Assert.Equal("NowaNazwa", rolaWBazie.Name);
        }
        //sprawdzanie czy rola istnieje
        [Fact]
        public async Task DodajRole_SprawdzanieCzyRolaIstnieje_ZwracaFalseIKomunikat()
        {
            // Arrange
           
            // Dodanie roli do bazy
            var rola = new IdentityRole
            {
                Id = "rola1",
                Name = "NazwaRoli",
                NormalizedName = "NAZWAROLI"
            };

            _kontekst.Roles.Add(rola);
            await _kontekst.SaveChangesAsync();

            ZarzadzajRolamiService sut = new ZarzadzajRolamiService(_roleManager, new DaneStartowe(), _mockUprawnien.Object, null,
                _jednostkaPracy.Object, _pobierajRole.Object, _pobierajUzytkownika.Object);

            var istnieje = await _roleManager.RoleExistsAsync("NazwaRoli");
            Assert.True(istnieje);

            // Act
            var wynik = await sut.DodajRole("NazwaRoli");
            var liczbaRol = await _kontekst.Roles.CountAsync();

            // Assert

            Assert.Equal(1, liczbaRol);
            Assert.False(wynik.Sukces);
            Assert.Equal("Rola o takiej nazwie już istnieje.", wynik.Komunikat);
        }
        public void Dispose()
        {
            _kontekst.Dispose();
            _polaczenie.Dispose();
        }
    }
}
