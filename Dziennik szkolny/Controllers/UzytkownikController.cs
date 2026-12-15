using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Domain.Entities;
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

        public UzytkownikController(IPobierajUzytkownika pobierajUzytkownika, IPobierajRole pobierajRole)
        {
            _pobierajUzytkownika = pobierajUzytkownika;
            _pobierajRole = pobierajRole;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> DaneOsobowe()
        {
            var uzytkownikId = User.FindFirst(ClaimTypes.NameIdentifier).Value;
            InformacjeUzytkownik informacjeUzytkownik = await _pobierajUzytkownika.PobierzInformacjeUzytkownikaPoIdLoginu(uzytkownikId);
            List<string> nazwyRol = await _pobierajRole.PobierzNazwyRolSprawdzanegoUzytkownikaAsync(uzytkownikId);
            var uzytkownik = await _pobierajUzytkownika.PobierzUzytkownikaPoIDAsync(uzytkownikId);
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
    }
}
