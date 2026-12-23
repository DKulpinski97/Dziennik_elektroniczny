using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Domain;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Domain.Komunikaty;
using Dziennik_szkolny.Domain.Stale;
using Dziennik_szkolny.ViewModel.Uzytkownik;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Dziennik_szkolny.Controllers
{
    [Authorize]
    public class UzytkownikController : Controller
    {
        private readonly IPobierajUzytkownika _pobierajUzytkownika;
        private readonly IPobierajRole _pobierajRole;
        private readonly IZarzadzajUzytkownikem _zarzadzajUzytkownikem;


        public UzytkownikController(IPobierajUzytkownika pobierajUzytkownika, IPobierajRole pobierajRole, IZarzadzajUzytkownikem zarzadzajUzytkownikem)
        {
            _pobierajUzytkownika = pobierajUzytkownika;
            _pobierajRole = pobierajRole;
            _zarzadzajUzytkownikem = zarzadzajUzytkownikem;
        }

        [HttpGet]
        [Authorize(Policy = NazwyPolityk.BezSuperAdmin)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> DaneOsobowe()
        {
            var uzytkownikId = User.FindFirst(ClaimTypes.NameIdentifier).Value;
            InformacjeUzytkownik informacjeUzytkownik = await _pobierajUzytkownika.PobierzInformacjeUzytkownikaPoIdLoginu(uzytkownikId);
            List<string> nazwyRol = await _pobierajRole.PobierzNazwyRolSprawdzanegoUzytkownikaAsync(uzytkownikId);
            var uzytkownik = await _pobierajUzytkownika.PobierzUzytkownikaPoIDAsync(uzytkownikId);
            try
            {
                DaneOsoboweViewModel daneOsoboweViewModel = new DaneOsoboweViewModel
                {
                    Email = uzytkownik.Email,
                    Imie = informacjeUzytkownik.Imie,
                    Nazwisko = informacjeUzytkownik.Nazwisko,
                    Pesel = informacjeUzytkownik.Pesel,
                    Telefon = informacjeUzytkownik.Telefon,
                    Miasto = informacjeUzytkownik.Miasto,
                    Ulica = informacjeUzytkownik.Ulica,
                    NrMieszkania = informacjeUzytkownik.NrMieszkania,
                    PosiadaneRole = nazwyRol.OrderBy(r => r).ToList()
                };
                return View(daneOsoboweViewModel);
            }
            catch (NullReferenceException)
            {
                TempData["TypWiadomosci"] = "danger";
                TempData["Wiadomosc"] = "Użytkownik nie ma danych osobowych";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception)
            {
                TempData["TypWiadomosci"] = "danger";
                TempData["Wiadomosc"] = "Problem z serwerem";
                return RedirectToAction("Index", "Home");
            }

        }
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ZmianaWlasnegoHasla()
        {
            return View(new ZmianaWlasnegoHaslaViewModel());
        }
        [HttpPost]
        public async Task<IActionResult> ZmianaWlasnegoHasla(ZmianaWlasnegoHaslaViewModel zmianaWlasnegoHaslaViewModel)
        {
            var uzytkownikId = User.FindFirst(ClaimTypes.NameIdentifier).Value;

            if (!ModelState.IsValid)
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = KomunikatyIdentity.BledneDane;
                return View(zmianaWlasnegoHaslaViewModel);
            }

            var wynik = await _zarzadzajUzytkownikem.ZmienHasloUzytkownikaAsync(uzytkownikId, zmianaWlasnegoHaslaViewModel.ObecneHaslo, zmianaWlasnegoHaslaViewModel.NoweHaslo);
            if (!wynik.Stan)
            {
                if (wynik.Komunikat.Contains(KomunikatyIdentity.ZostalesZablokowany))
                {
                    TempData["TypWiadomosci"] = "danger";
                    TempData["Wiadomosc"] = wynik.Komunikat;
                    return RedirectToAction("Login", "Logowanie");
                }

                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = wynik.Komunikat;
                return View(zmianaWlasnegoHaslaViewModel);
            }

            TempData["TypWiadomosci"] = "success";
            TempData["Wiadomosc"] = wynik.Komunikat;
            return RedirectToAction("Index", "Home");
        }
    }
}
