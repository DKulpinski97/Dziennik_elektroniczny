using Dziennik_szkolny.Application.Interfejsy;
using Dziennik_szkolny.Application.Interfejsy.DaneStartowe;
using Dziennik_szkolny.Application.Interfejsy.Klasa;
using Dziennik_szkolny.Application.Interfejsy.Plany;
using Dziennik_szkolny.Application.Interfejsy.Przedmioty;
using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uczen;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Application.Serwisy.Uzytkownik;
using Dziennik_szkolny.Application.Walidacja.Uzytkownik;
using Dziennik_szkolny.Domain.KlasyPomocnicze;
using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.Infrastructure;
using Dziennik_szkolny.Infrastructure.DaneStartowe;
using Dziennik_szkolny.Infrastructure.DaneStartowe.Serwisy;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.Infrastructure.Serwisy;
using Dziennik_szkolny.Infrastructure.Serwisy.Klasa;
using Dziennik_szkolny.Infrastructure.Serwisy.Plany;
using Dziennik_szkolny.Infrastructure.Serwisy.Przedmiot;
using Dziennik_szkolny.Infrastructure.Serwisy.Role;
using Dziennik_szkolny.Infrastructure.Serwisy.Uczen;
using Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Weryfikacja security stamp przy każdym żądaniu (domyślnie co 30 minut):
// zmiana hasła lub ról albo usunięcie konta unieważnia sesję od razu,
// kosztem dodatkowego zapytania do bazy przy każdym żądaniu.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// Blokuje dostęp użytkownikom z rolą SuperAdmin, pozostałym pozwala na dostęp.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(NazwyPolityk.BezSuperAdmin, policy =>
    {
        policy.RequireAssertion(context =>
            !context.User.IsInRole(NazwyRoli.SuperAdmin));
    });
});

// Konfiguracja bazy danych MySQL z włączonym Lazy Loading
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseLazyLoadingProxies();

    var connectionString = builder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Brak connection stringa DefaultConnection.");

    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

builder.Services.AddIdentity<LoginUzytkownika, IdentityRole>(options =>
{

    options.Password.RequiredLength = OgraniczeniaHasla.MinimalnaDlugosc;          // Minimalna długość hasła
    options.Password.RequireDigit = OgraniczeniaHasla.RequireDigit;         // Wymagana cyfra
    options.Password.RequireLowercase = OgraniczeniaHasla.RequireLowercase;     // Wymagana mała litera
    options.Password.RequireUppercase = OgraniczeniaHasla.RequireUppercase;     // Wymagana wielka litera
    options.Password.RequireNonAlphanumeric = OgraniczeniaHasla.RequireNonAlphanumeric; // Wymagany znak specjalny
    options.Lockout.MaxFailedAccessAttempts = 5;                       // Liczba prób przed blokadą
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);  // Czas trwania blokady
    options.Lockout.AllowedForNewUsers = true;                        // Blokada dotyczy też nowych kont
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Własne serwisy
//Generowanie danych startowych
builder.Services.AddSingleton<DaneStartowe>();
builder.Services.AddScoped<IDodajDaneStartowe, DodajDaneStartowe>();
builder.Services.AddScoped<IWalidatorDanychStartowych, WalidatorDanychStartowych>();
builder.Services.AddScoped<DodajRoleStartowe>();
builder.Services.AddScoped<DodajLoginyStartowe>();
builder.Services.AddScoped<PrzypiszRoleStartowe>();
builder.Services.AddScoped<PrzypiszInformacjeStartowe>();
builder.Services.AddScoped<DodajUprawnieniaZarzadzaniaRoli>();
builder.Services.AddScoped<DodajKlasyStartowe>();
builder.Services.AddScoped<DodajUczniowStartowych>();
builder.Services.AddScoped<DodajPrzedmiotyStartowe>();
builder.Services.AddScoped<DodajPrzypisaniePrzedmioty>();
builder.Services.AddScoped<DodajWpisPlanu>();

//zażądzanie użytkownikami
builder.Services.AddScoped<IZarzadzajRolami, ZarzadzajRolamiService>();
builder.Services.AddScoped<IZarzadzajUzytkownikem, ZarzadzajUzytkownikemService>();
builder.Services.AddScoped<IObslugaUzytkownika, ObslugaUzytkownika>();

//sewisy weryfikujące dane
builder.Services.AddScoped<IWeryfikacjaDanychLogowania, WeryfikacjaDanychLogowaniaService>();
builder.Services.AddScoped<WalidacjaDanychUzytkownika>();

//Serwisy infrastruktury
builder.Services.AddScoped<IPobierajRole, PobierajRoleService>();
builder.Services.AddScoped<IPobierajUzytkownika, PobierajUzytkownikaService>();
builder.Services.AddScoped<IJednostkaPracy, JednostkaPracy>();
builder.Services.AddScoped<IPobierajUprawnieniaRoli, PobierajUprawnieniaRoli>();
builder.Services.AddScoped<IPobierajKlase, PobierajKlaseService>();
builder.Services.AddScoped<IPobierajUcznia, PobierajUczniaService>();
builder.Services.AddScoped<IPobierajPrzedmiot, PobierajPrzedmiot>();
builder.Services.AddScoped<IPobierajWpisPlanu, PobierajWpisPlanuService>();

builder.Services.Configure<SuperAdminOptions>(builder.Configuration.GetSection("SuperAdmin"));


// Wspólna polityka bezpieczeństwa ciasteczek.
// Development: dopuszcza HTTP i HTTPS.
// Production: wymaga HTTPS.
var securePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.ConfigureApplicationCookie(options =>
{
    // Adres przekierowania dla niezalogowanego użytkownika.
    options.LoginPath = "/Logowanie/Login";

    // Adres przekierowania dla użytkownika bez wymaganych uprawnień.
    options.AccessDeniedPath = "/Logowanie/BrakDostepu";

    // Czas ważności ciasteczka uwierzytelniającego.
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);

    // Odświeża czas ważności ciasteczka podczas aktywności użytkownika.
    options.SlidingExpiration = true;

    // Określa, czy ciasteczko może być przesyłane przez HTTP.
    options.Cookie.SecurePolicy = securePolicy;
});

// Rejestracja obsługi kontrolerów MVC i widoków Razor.
builder.Services.AddControllersWithViews(options =>
{
    // Automatyczna weryfikacja tokenu anty-CSRF dla metod
    // zmieniających stan aplikacji (POST, PUT, DELETE).
    // Brak lub nieprawidłowy token powoduje odrzucenie żądania.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Konfiguracja zasad dotyczących kont użytkowników Identity.
builder.Services.Configure<IdentityOptions>(options =>
{
    // Wymusza unikalność adresu e-mail wśród użytkowników.
    options.User.RequireUniqueEmail = true;

    // Określa znaki dozwolone w nazwie użytkownika.
    options.User.AllowedUserNameCharacters = ZasadyLogowania.DozwoloneZnaki;
});

// Konfiguracja ciasteczka przechowującego token anty-CSRF.
builder.Services.AddAntiforgery(options =>
{
    // Stosuje tę samą politykę HTTPS co ciasteczko Identity.
    options.Cookie.SecurePolicy = securePolicy;
});

var app = builder.Build();
var logger = app.Services.GetRequiredService<ILogger<Program>>();
using (var scope = app.Services.CreateScope())
{
    //Pobieranie appsettings
    var superAdminOptions = scope.ServiceProvider.GetRequiredService<IOptions<SuperAdminOptions>>();
    try
    {
        var sprawdzenieSeed = scope.ServiceProvider.GetRequiredService<IWalidatorDanychStartowych>();
        var seeder = scope.ServiceProvider.GetRequiredService<IDodajDaneStartowe>();
        var serwis = scope.ServiceProvider.GetRequiredService<IPobierajUzytkownika>();

        if (!await serwis.CzyIstniejaUzytkownicyAsync())
        {
            if (app.Environment.IsProduction())
            {
                await seeder.DodajDaneStartoweAsync(false, superAdminOptions);
            }
            else
            {
                sprawdzenieSeed.WeryfikacjeDanychStartowych();
                await seeder.DodajDaneStartoweAsync(true, null);
            }

        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Błąd danych startowych podczas seedowania.");
        throw;
    }
}


// Obsługa błędów
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}


app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Identity
app.UseAuthentication();
app.UseAuthorization();


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Logowanie}/{action=Login}/{id?}"
);


app.Run();
