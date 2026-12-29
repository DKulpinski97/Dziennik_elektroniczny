using Dziennik_szkolny.Application.Serwisy.Uzytkownik;
using Dziennik_szkolny.Application.Walidacja.Uzytkownik;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.Infrastructure;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.Infrastructure.Serwisy;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik;
using Dziennik_szkolny.ViewModel.Uzytkownik;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace Dziennik_szkolny.Tests
{
    public class BazaTestowaUzytkownikow : IDisposable
    {
        protected readonly SqliteConnection _polaczenie;
        protected readonly AppDbContext _kontekst;
        protected readonly UserManager<LoginUzytkownika> _userManager;
        protected readonly ObslugaUzytkownika _sut;
        protected readonly ZarzadzajUzytkownikemService _zarzadzajUzytkownikemService;
        protected const string StaleHaslo = "qweQWE123!@#";

        public BazaTestowaUzytkownikow()
        {
            _polaczenie = new SqliteConnection("DataSource=:memory:");
            _polaczenie.Open();

            var opcje = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_polaczenie)
                .UseLazyLoadingProxies()
                .Options;

            _kontekst = new AppDbContext(opcje);
            _kontekst.Database.EnsureCreated();

            var roleManager = new RoleManager<IdentityRole>(
                new RoleStore<IdentityRole>(_kontekst),
                new IRoleValidator<IdentityRole>[]
                {
                    new RoleValidator<IdentityRole>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance);

            var identityOptions = Options.Create(new IdentityOptions
            {
                Password =
                {
                    RequiredLength = OgraniczeniaHasla.MinimalnaDlugosc,
                    RequireDigit = OgraniczeniaHasla.RequireDigit,
                    RequireLowercase = OgraniczeniaHasla.RequireLowercase,
                    RequireUppercase = OgraniczeniaHasla.RequireUppercase,
                    RequireNonAlphanumeric = OgraniczeniaHasla.RequireNonAlphanumeric
                },
                User =
                {
                    RequireUniqueEmail = true,
                    AllowedUserNameCharacters = ZasadyLogowania.DozwoloneZnaki
                }
            });

            _userManager = new UserManager<LoginUzytkownika>(
                new UserStore<LoginUzytkownika>(_kontekst),
                identityOptions,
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
                NullLogger<UserManager<LoginUzytkownika>>.Instance);

            var services = new ServiceCollection();

            services.AddLogging();
            services.AddDataProtection();

            services
                .AddAuthentication(IdentityConstants.ApplicationScheme)
                .AddCookie(IdentityConstants.ApplicationScheme);

            var serviceProvider = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext
            {
                RequestServices = serviceProvider
            };

            var httpContextAccessor = new HttpContextAccessor
            {
                HttpContext = httpContext
            };

            var claimsFactory = new UserClaimsPrincipalFactory<LoginUzytkownika>(
                _userManager,
                identityOptions);

            var signInManager = new SignInManager<LoginUzytkownika>(
                _userManager,
                httpContextAccessor,
                claimsFactory,
                identityOptions,
                NullLogger<SignInManager<LoginUzytkownika>>.Instance,
                serviceProvider.GetRequiredService<IAuthenticationSchemeProvider>(),
                new DefaultUserConfirmation<LoginUzytkownika>());

            var pobierajRole = new PobierajRoleService(roleManager, _kontekst);

            _sut = new ObslugaUzytkownika(
                new WeryfikacjaDanychLogowaniaService(_userManager),
                pobierajRole,
                new ZarzadzajUzytkownikemService(
                    _userManager,
                    _kontekst,
                    signInManager,
                    NullLogger<ZarzadzajUzytkownikemService>.Instance),
                new PobierajUzytkownikaService(_userManager, _kontekst),
                new WalidacjaDanychUzytkownika(),
                new JednostkaPracy(_kontekst),
                new DaneStartowe(),
                new PobierajUprawnieniaRoli(_kontekst, pobierajRole),
                NullLogger<ObslugaUzytkownika>.Instance);

            _zarzadzajUzytkownikemService = new ZarzadzajUzytkownikemService(
                _userManager,
                _kontekst,
                signInManager,
                NullLogger<ZarzadzajUzytkownikemService>.Instance);
        }

        protected async Task<(ClaimsPrincipal Admin, string IdRoli)>
            PrzygotujAdminaAsync()
        {
            var admin = await DodajRoleAsync(NazwyRoli.Admin);
            var dyrektor = await DodajRoleAsync(NazwyRoli.Dyrektor);

            await DodajHierarchieRolAsync(admin.Id, dyrektor.Id);

            var adminUzytkownik = await DodajUzytkownika(
                "Admin",
                "Admin@gmail.com",
                StaleHaslo,
                new List<string> { admin.Id });

            var adminPrincipal = UtworzClaimsPrincipal(
                adminUzytkownik,
                NazwyRoli.Admin);

            return (adminPrincipal, dyrektor.Id);
        }

        protected static T NowyModel<T>(
            string login,
            string email,
            string pesel,
            string idRoli)
            where T : SzkieletUzytkownikaViewModel, new()
        {
            var model = new T
            {
                Login = login,
                Email = email,
                Imie = "Jan",
                Nazwisko = "Kowalski",
                Pesel = pesel,
                Telefon = "500100100",
                Miasto = "Warszawa",
                Ulica = "Marszałkowska",
                NrMieszkania = "11",
                WybraneRole = new List<string> { idRoli }
            };

            if (model is DodajUzytkownikaViewModel dodaj)
            {
                dodaj.Haslo = StaleHaslo;
            }

            return model;
        }

        protected static ClaimsPrincipal UtworzClaimsPrincipal(
            LoginUzytkownika uzytkownik,
            params string[] role)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, uzytkownik.Id),
                new(ClaimTypes.Name, uzytkownik.UserName!)
            };

            claims.AddRange(role.Select(
                rola => new Claim(ClaimTypes.Role, rola)));

            return new ClaimsPrincipal(
                new ClaimsIdentity(claims, "Test"));
        }

        protected async Task<LoginUzytkownika> DodajUzytkownika(
            string nazwaUzytkownika,
            string email,
            string haslo,
            List<string> idRole)
        {
            var uzytkownik = new LoginUzytkownika
            {
                UserName = nazwaUzytkownika,
                Email = email
            };

            var wynik = await _userManager.CreateAsync(uzytkownik, haslo);

            Assert.True(wynik.Succeeded, string.Join("; ", wynik.Errors.Select(e => e.Description)));

            foreach (var idRoli in idRole)
            {
                var rola = await _kontekst.Roles.FindAsync(idRoli);

                if (rola != null)
                {
                    await _userManager.AddToRoleAsync(
                        uzytkownik, rola.Name!);
                }
            }

            return uzytkownik;
        }

        protected async Task<IdentityRole> DodajRoleAsync(string nazwa)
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

        protected async Task DodajHierarchieRolAsync(
            string idZarzadzajace,
            string idZarzadzane)
        {
            _kontekst.UprawnieniaZarzadzaniaRola.Add(
                new UprawnienieZarzadzaniaRola
                {
                    RolaZarzadzajacaId = idZarzadzajace,
                    RolaZarzadzanaId = idZarzadzane
                });

            await _kontekst.SaveChangesAsync();
        }

        public void Dispose()
        {
            _kontekst.Dispose();
            _polaczenie.Dispose();
        }
    }
}
