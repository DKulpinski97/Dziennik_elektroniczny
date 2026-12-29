using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Domain.Komunikaty;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.ViewModel.Uzytkownik;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dziennik_szkolny.Infrastructure.Serwisy.Uzytkownik
{

    public class ZarzadzajUzytkownikemService : IZarzadzajUzytkownikem
    {

        private readonly UserManager<LoginUzytkownika> _userManager;
        private readonly AppDbContext _dbContext;
        private readonly SignInManager<LoginUzytkownika> _signInManager;
        private readonly ILogger<ZarzadzajUzytkownikemService> _logger;

        public ZarzadzajUzytkownikemService(UserManager<LoginUzytkownika> userManager, AppDbContext dbContext, SignInManager<LoginUzytkownika> signInManager, ILogger<ZarzadzajUzytkownikemService> logger)
        {
            _userManager = userManager;
            _dbContext = dbContext;
            _signInManager = signInManager;
            _logger = logger;
        }

        public async Task<bool> DodajUzytkownikaAsync(DodajUzytkownikaViewModel model)
        {
            var nowyLogin = new LoginUzytkownika
            {
                UserName = model.Login,
                Email = model.Email
            };

            var wynik = await _userManager.CreateAsync(nowyLogin, model.Haslo);

            return wynik.Succeeded;
        }
        public async Task<bool> EdytujUzytkownikaAsync(EdytujUzytkownikaViewModel model, bool zmienHaslo)
        {
            var uzytkownik = await _userManager.FindByIdAsync(model.IdUzytkownika);

            if (uzytkownik == null)
            {
                return false;
            }

            uzytkownik.UserName = model.Login;
            uzytkownik.Email = model.Email;

            if (zmienHaslo)
            {
                uzytkownik.PasswordHash =
                    _userManager.PasswordHasher.HashPassword(
                        uzytkownik,
                        model.Haslo);
            }
            var wynik = await _userManager.UpdateAsync(uzytkownik);

            return wynik.Succeeded;
        }
        public async Task<bool> DodajRoleUzytkownikowiAsync(LoginUzytkownika uzytkownik, List<string> idRol)
        {
            if (idRol == null || idRol.Count == 0)
            {
                return false;
            }

            var przypisaneRole = idRol
                .Distinct()
                .Select(idRoli => new IdentityUserRole<string>
                {
                    UserId = uzytkownik.Id,
                    RoleId = idRoli
                })
                .ToList();

            await _dbContext.UserRoles.AddRangeAsync(przypisaneRole);

            await _dbContext.SaveChangesAsync();

            return true;
        }
        public async Task<bool> DodajInformacjeUzytkownikaAsync(LoginUzytkownika uzytkownik, SzkieletUzytkownikaViewModel model)
        {
            var informacje = new InformacjeUzytkownik
            {
                IdUzytkownika = uzytkownik.Id,
                Imie = model.Imie,
                Nazwisko = model.Nazwisko,
                Pesel = model.Pesel,
                Telefon = model.Telefon,
                Miasto = model.Miasto,
                Ulica = model.Ulica,
                NrMieszkania = model.NrMieszkania
            };

            await _dbContext.InformacjeUzytkownik.AddAsync(informacje);
            var wynik = await _dbContext.SaveChangesAsync();

            return wynik > 0;
        }

        public async Task<bool> EdytujInformacjeUzytkownikaAsync(InformacjeUzytkownik informacjeUzytkownika)
        {
            _dbContext.InformacjeUzytkownik.Update(informacjeUzytkownika);

            var wynik = await _dbContext.SaveChangesAsync();
            return wynik > 0;
        }
        public async Task<bool> UsunWszystkieRoleUzytkownikowiAsync(string login)
        {
            var uzytkownik = await _userManager.FindByNameAsync(login);

            if (uzytkownik == null)
            {
                return false;
            }

            var obecneRole = await _userManager.GetRolesAsync(uzytkownik);

            if (!obecneRole.Any())
            {
                return true;
            }

            var wynik = await _userManager.RemoveFromRolesAsync(
                uzytkownik,
                obecneRole);

            return wynik.Succeeded;
        }
        public async Task<(bool Stan, string komunikat)> UsunUzytkownika(string idUzytkownika)
        {
            try
            {
                var uzytkownik = await _userManager.FindByIdAsync(idUzytkownika);
                if (uzytkownik == null)
                {
                    return (false, "Nie znaleziono użytkownika.");
                }
                var wynik = await _userManager.DeleteAsync(uzytkownik);

                if (!wynik.Succeeded)
                {
                    var komunikat = string.Join("; ", wynik.Errors.Select(e => e.Description));

                    return (false, komunikat);
                }

                return (true, "Użytkownik został usunięty.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Błąd podczas usuwania użytkownika o ID {IdUzytkownika}.", idUzytkownika);
                return (false, "Wystąpił błąd podczas usuwania użytkownika.");
            }
        }
        public async Task<bool> AktualizujSecurityStampAsync(string idUzytkownika)
        {
            var uzytkownik = await _userManager.FindByIdAsync(idUzytkownika);

            if (uzytkownik == null)
            {
                return false;
            }

            var wynik = await _userManager.UpdateSecurityStampAsync(uzytkownik);

            return wynik.Succeeded;
        }

        public async Task<(bool Stan, string Komunikat)> ZmienHasloUzytkownikaAsync(string idUzytkownika, string obecneHaslo, string noweHaslo)
        {
            if (obecneHaslo == noweHaslo)
            {
                return (false, KomunikatyIdentity.IdentyczneHasla);
            }
            var uzytkownik = await _userManager.FindByIdAsync(idUzytkownika);

            var wynikZablokowania = await WylogujZablokowanegoUzytkownikaAsync(uzytkownik);
            if (wynikZablokowania.Stan)
            {
                return (false, wynikZablokowania.Komunikat);
            }

            var wynik = await _userManager.ChangePasswordAsync(uzytkownik, obecneHaslo, noweHaslo);

            if (!wynik.Succeeded)
            {
                var komunikat = string.Join(" ", wynik.Errors.Select(blad => blad.Code switch
                {
                    nameof(IdentityErrorDescriber.PasswordMismatch) => KomunikatyIdentity.NieprawidloweObecneHaslo,
                    nameof(IdentityErrorDescriber.PasswordTooShort) => KomunikatyIdentity.HasloZaKrotkie,
                    nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => KomunikatyIdentity.HasloBezZnakuSpecjalnego,
                    nameof(IdentityErrorDescriber.PasswordRequiresDigit) => KomunikatyIdentity.HasloBezCyfry,
                    nameof(IdentityErrorDescriber.PasswordRequiresLower) => KomunikatyIdentity.HasloBezMalejLitery,
                    nameof(IdentityErrorDescriber.PasswordRequiresUpper) => KomunikatyIdentity.HasloBezWielkiejLitery,
                    _ => KomunikatyIdentity.NieoczekiwanyBlad
                }));
                if (komunikat == KomunikatyIdentity.NieprawidloweObecneHaslo)
                {
                    await _userManager.AccessFailedAsync(uzytkownik);
                }
                wynikZablokowania = await WylogujZablokowanegoUzytkownikaAsync(uzytkownik);
                if (wynikZablokowania.Stan)
                {
                    komunikat = wynikZablokowania.Komunikat;
                }
                return (false, komunikat);
            }
            await _signInManager.RefreshSignInAsync(uzytkownik);
            await _userManager.ResetAccessFailedCountAsync(uzytkownik);
            return (true, KomunikatyIdentity.UdanaZmianaHasla);
        }
        private async Task<(bool Stan, string Komunikat)> WylogujZablokowanegoUzytkownikaAsync(LoginUzytkownika loginUzytkownika)
        {
            if (await _userManager.IsLockedOutAsync(loginUzytkownika))
            {
                var koniecBlokady = await _userManager.GetLockoutEndDateAsync(loginUzytkownika);
                var czasPolski = TimeZoneInfo.ConvertTime((DateTimeOffset)koniecBlokady, TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
                string komunikat = $"{KomunikatyIdentity.ZostalesZablokowany} {czasPolski:yyyy-MM-dd HH:mm:ss}.";
                await _signInManager.SignOutAsync();
                return (true, komunikat);
            }
            return (false, string.Empty);
        }
    }
}
