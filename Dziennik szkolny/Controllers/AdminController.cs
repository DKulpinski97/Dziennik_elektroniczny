using Dziennik_szkolny.Application.Interfejsy.Role;
using Dziennik_szkolny.Application.Interfejsy.Uzytkownik;
using Dziennik_szkolny.Application.Mapery;
using Dziennik_szkolny.Application.ObiektyTransferuDanych;
using Dziennik_szkolny.Domain;
using Dziennik_szkolny.Domain.Entities;
using Dziennik_szkolny.Domain.reguly;
using Dziennik_szkolny.Infrastructure.Identyfikatory;
using Dziennik_szkolny.ViewModel.Rola;
using Dziennik_szkolny.ViewModel.Uzytkownik;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Dziennik_szkolny.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly IZarzadzajRolami _roleService;
        private readonly IZarzadzajUzytkownikem _uzytkownikService;
        private readonly MapowanieRoli _mapowanieRoli;
        private readonly MapowanieUzytkownika _mapowanieUzytkownika;
        private readonly IPobierajRole _pobierajRole;
        private readonly IObslugaUzytkownika _obslugaUzytkownika;
        private readonly IPobierajUzytkownika _pobierajUzytkownika;
        private readonly IPobierajUprawnieniaRoli _pobierajUprawnieniaRoli;


        public AdminController(IZarzadzajRolami roleService, IZarzadzajUzytkownikem uzytkownikService, IPobierajRole pobierajRole,
            IObslugaUzytkownika obslugaUzytkownika, IPobierajUzytkownika pobierajUzytkownika, IPobierajUprawnieniaRoli pobierajUprawnieniaRoli)
        {
            _roleService = roleService;
            _uzytkownikService = uzytkownikService;
            _mapowanieRoli = new MapowanieRoli(); ;
            _pobierajRole = pobierajRole;
            _mapowanieUzytkownika = new MapowanieUzytkownika();
            _obslugaUzytkownika = obslugaUzytkownika;
            _pobierajUzytkownika = pobierajUzytkownika;
            _pobierajUprawnieniaRoli = pobierajUprawnieniaRoli;
        }
        /*=================Zarządzanie Rolami==================*/

        [HttpGet]
        [Authorize(Roles = NazwyRoli.Admin)]
        public async Task<IActionResult> KontrolerZarzadzajRolami()
        {
            var role = await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User);
            if (role == null || !role.Any())
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Krytyczny błąd: Brak dostępnych ról do zarządzania. Prawdopodobnie wystąpił problem z bazą danych.";
                return RedirectToAction("Index", "Home");
            }
            var tmp = _roleService.PodzierRoleNaSystemoweIPozostale(User, role);
            WidokRoliViewModel widokRoliViewModel = new WidokRoliViewModel
            {
                RoleSystemowe = tmp.RoleSystemowe,
                PozostaleRole = tmp.PozostaleRole
            };

            return View("MenuRol", widokRoliViewModel);
        }
        [HttpGet]
        [Authorize(Roles = NazwyRoli.Admin)]
        public async Task<IActionResult> ZarzadzajRolami()
        {
            var role = await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User);
            if (role == null || !role.Any())
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Krytyczny błąd: Brak dostępnych ról do zarządzania. Prawdopodobnie wystąpił problem z bazą danych.";
                return RedirectToAction(nameof(KontrolerZarzadzajRolami));
            }
            var tmp = _roleService.PodzierRoleNaSystemoweIPozostale(User, role);
            return View(tmp.PozostaleRole);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.Admin)]
        public async Task<IActionResult> DodajRole(string nazwaRoli)
        {
            if (string.IsNullOrWhiteSpace(nazwaRoli))
            {
                ViewData["TypWiadomosci"] = "info";
                ViewData["Wiadomosc"] = OgraniczeniaNazwyRoli.KomunikatBledu;

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }
            string idZarzadzajacejRoli = await _pobierajRole.PobierzIdRoliPoNazwieAsync(NazwyRoli.Admin);
            var wynik = await _roleService.KontrolaDodawaRoliAsync(idZarzadzajacejRoli, nazwaRoli);

            if (!wynik.Sukces)
            {
                ViewData["TypWiadomosci"] = "info";
                ViewData["Wiadomosc"] = wynik.Komunikat;

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }

            TempData["TypWiadomosci"] = "success";
            TempData["Wiadomosc"] = wynik.Komunikat;
            return RedirectToAction(nameof(ZarzadzajRolami));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.Admin)]
        public async Task<IActionResult> ZmienNazweRoli(string RoleId, string NowaNazwaRoli, string StaraNazwaRoli)
        {
            if (string.IsNullOrWhiteSpace(RoleId))
            {
                ViewData["TypWiadomosci"] = "info";
                ViewData["Wiadomosc"] = "Nie wybrano roli.";

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }
            var Weryfikacja = await _pobierajUprawnieniaRoli.CzyMozeZarzadzacRolaAsync(User, RoleId);
            if (Weryfikacja.CzyMoze == false)
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = Weryfikacja.Komunikat;
                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }
            var wynik = await _roleService.ZmienNazweRoli(RoleId, NowaNazwaRoli, StaraNazwaRoli);

            if (!wynik.Sukces)
            {
                ViewData["TypWiadomosci"] = "info";
                ViewData["Wiadomosc"] = wynik.Komunikat;

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                ViewBag.RolaId = RoleId;
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }
            TempData["TypWiadomosci"] = "success";
            TempData["Wiadomosc"] = wynik.Komunikat;

            return RedirectToAction(nameof(ZarzadzajRolami));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.Admin)]
        public async Task<IActionResult> UsunRole(string RoleId)
        {
            if (string.IsNullOrWhiteSpace(RoleId))
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = "Należy wybrać rolę do usunięcia.";

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }
            string RolaAdminId = await _pobierajRole.PobierzIdRoliPoNazwieAsync(NazwyRoli.Admin);
            var wynik = await _roleService.UsunRole(RoleId, RolaAdminId);


            if (!wynik.Sukces)
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = wynik.Komunikat;

                var podzieloneRole = await PobierzIPodzielRoleAsync();
                return View("ZarzadzajRolami", podzieloneRole.PozostaleRole);
            }

            TempData["TypWiadomosci"] = "success";
            TempData["Wiadomosc"] = wynik.Komunikat;

            return RedirectToAction(nameof(ZarzadzajRolami));
        }



        /*=================Dodawanie Użytkownika==================*/


        [HttpGet]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> DodajUzytkownika()
        {
            var role = await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User);

            DodajUzytkownikaViewModel dodajUzytkownikaViewModel = _mapowanieUzytkownika.MapujDostepneRoleVievModel(role);
            return View("DodajUzytkownika", dodajUzytkownikaViewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> DodajUzytkownika(DodajUzytkownikaViewModel dodajUzytkownikaViewModel)
        {
            if (!ModelState.IsValid)
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = "Przynajmniej jedno pole nie zostało uzupełnione lub zawiera nieprawidłowe informacje.";
                await UzupelnijDostepneRoleAsync(dodajUzytkownikaViewModel);
                return View("DodajUzytkownika", dodajUzytkownikaViewModel);
            }

            var wynik = await _obslugaUzytkownika.DodajUzytkownikaAsync(dodajUzytkownikaViewModel, User);

            if (wynik.CzyUdane)
            {
                TempData["TypWiadomosci"] = "success";
                TempData["Wiadomosc"] = wynik.Komunikat;

                return RedirectToAction(nameof(DodajUzytkownika));
            }
            ViewData["TypWiadomosci"] = "info";
            ViewData["Wiadomosc"] = wynik.Komunikat;
            await UzupelnijDostepneRoleAsync(dodajUzytkownikaViewModel);
            return View("DodajUzytkownika", dodajUzytkownikaViewModel);
        }


        /*=================Wybór Użytkowników==================*/


        [HttpGet]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> ZarzadzajUzytkownikem()
        {
            var wynik = await _obslugaUzytkownika.PodzielUzytkownikowNaRodzicowIPracownikowAsync(User);

            ViewBag.Rodzice = wynik.Rodzice;
            ViewBag.Pracownicy = wynik.Pracownicy;

            return View();
        }




        /*=================Przygotowanie danych do edycji==================*/


        [HttpGet]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> PrzygotujUzytkownikaDoEdycji(string idUzytkownika)
        {
            if (string.IsNullOrEmpty(idUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie wybrano użytkownika.";

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            var brakDostepu = await CzyMozeZarzadzac(User, idUzytkownika);
            if (brakDostepu != null)
            {
                return brakDostepu;
            }

            LoginUzytkownika uzytkownik = await _pobierajUzytkownika.PobierzUzytkownikaPoIDAsync(idUzytkownika);
            if (uzytkownik == null)
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie znaleziono użytkownika.";

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            InformacjeUzytkownik informacjeUzytkownik = await _pobierajUzytkownika.PobierzInformacjeUzytkownikaPoIdLoginu(idUzytkownika);
            if (informacjeUzytkownik == null)
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Brak danych osobowych użytkownika.";

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            var ListaIdRolUzytkownika = await _pobierajRole.PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(idUzytkownika);
            var dostempneRole = _mapowanieRoli.MapujRoleNaSelectList(await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User));
            var viewModelUzytkownika = _mapowanieUzytkownika.MapujNaUzytkownikaViewModel(informacjeUzytkownik, uzytkownik, ListaIdRolUzytkownika.ToList(), dostempneRole);
            return View("EdytujUzytkownika", viewModelUzytkownika);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> EdytujDaneUzytkownika(EdytujUzytkownikaViewModel edytujUzytkownikaViewModel)
        {
            if (edytujUzytkownikaViewModel == null || string.IsNullOrEmpty(edytujUzytkownikaViewModel.IdUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Błąd podczas próby edycji danych użytkownika.";

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }

            var brakDostepu = await CzyMozeZarzadzac(User, edytujUzytkownikaViewModel.IdUzytkownika);

            if (brakDostepu != null)
            {
                return brakDostepu;
            }

            if (!ModelState.IsValid)
            {
                ViewData["TypWiadomosci"] = "danger";
                ViewData["Wiadomosc"] = "Przynajmniej jedno pole nie zostało uzupełnione lub zawiera nieprawidłowe informacje.";

                await UzupelnijDostepneRoleAsync(edytujUzytkownikaViewModel);

                return View("EdytujUzytkownika", edytujUzytkownikaViewModel);
            }

            var obecneRole = await _pobierajRole.PobierzRoleIdUzytkownikaPoIdUzytkownikaAsync(edytujUzytkownikaViewModel.IdUzytkownika);

            var odbieraneRole = obecneRole.Except(edytujUzytkownikaViewModel.WybraneRole).ToList();
            if (odbieraneRole.Count > 0)
            {
                var idRoliRodzica = await _pobierajRole.PobierzIdRoliPoNazwieAsync(NazwyRoli.Rodzic);

                var idRoliNauczyciela = await _pobierajRole.PobierzIdRoliPoNazwieAsync(NazwyRoli.Nauczyciel);

                await UzupelnijDostepneRoleAsync(edytujUzytkownikaViewModel);
                if (odbieraneRole.Contains(idRoliRodzica) && await _pobierajUzytkownika.CzyUzytkownikJestOpiekunemAsync(edytujUzytkownikaViewModel.IdUzytkownika))
                {
                    ViewData["TypWiadomosci"] = "info";
                    ViewData["Wiadomosc"] = "Nie można pozbawić roli opiekuna użytkownika, który jest opiekunem ucznia.";

                    return View("EdytujUzytkownika", edytujUzytkownikaViewModel);
                }
                if (odbieraneRole.Contains(idRoliNauczyciela))
                {
                    if (await _pobierajUzytkownika.CzyUzytkownikProwadziPrzedmiotAsync(edytujUzytkownikaViewModel.IdUzytkownika))
                    {
                        ViewData["TypWiadomosci"] = "info";
                        ViewData["Wiadomosc"] = "Nie można pozbawić roli nauczyciela, który prowadzi przedmiot.";

                        return View("EdytujUzytkownika", edytujUzytkownikaViewModel);
                    }

                    if (await _pobierajUzytkownika.CzyUzytkownikJestWychowawcaAsync(edytujUzytkownikaViewModel.IdUzytkownika))
                    {
                        ViewData["TypWiadomosci"] = "info";
                        ViewData["Wiadomosc"] = "Nie można pozbawić roli nauczyciela, który jest wychowawcą klasy.";

                        return View("EdytujUzytkownika", edytujUzytkownikaViewModel);
                    }
                }
            }

            var wynik = await _obslugaUzytkownika.EdytujUzytkownikaAsync(edytujUzytkownikaViewModel, User);

            if (wynik.CzyUdane)
            {
                TempData["TypWiadomosci"] = "success";
                TempData["Wiadomosc"] = wynik.Komunikat;

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }

            ViewData["TypWiadomosci"] = "info";
            ViewData["Wiadomosc"] = wynik.Komunikat;

            if (wynik.Komunikat == OgraniczeniaHasla.KomunikatBledu)
            {
                ModelState.AddModelError(nameof(edytujUzytkownikaViewModel.Haslo), "Nieprawidłowe hasło");
            }

            await UzupelnijDostepneRoleAsync(edytujUzytkownikaViewModel);

            return View("EdytujUzytkownika", edytujUzytkownikaViewModel);
        }

        /*=================Usuwanie użytkownika==================*/


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = NazwyRoli.RolePanelAdministracyjnego)]
        public async Task<IActionResult> UsunUzytkownika(string idUzytkownika)
        {
            if (string.IsNullOrEmpty(idUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie wybrano użytkownika.";

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }

            var brakDostepu = await CzyMozeZarzadzac(User, idUzytkownika);
            if (brakDostepu != null)
            {
                return brakDostepu;
            }
            if ((await _pobierajRole.PobierzNazwyRolSprawdzanegoUzytkownikaAsync(idUzytkownika)).Contains(NazwyRoli.Admin) &&
                (await _pobierajUzytkownika.PobierzUzytkownikowPoNazwachRolAsync(new List<string> { NazwyRoli.Admin })).Count == 1)
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie można usunąć ostatniego administratora.";
                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }

            if (await _pobierajUzytkownika.CzyUzytkownikJestOpiekunemAsync(idUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie można usunąć użytkownika, który jest opiekunem ucznia.";
                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            else if (await _pobierajUzytkownika.CzyUzytkownikProwadziPrzedmiotAsync(idUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie można usunąć użytkownika, który prowadzi przedmiot.";
                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            else if (await _pobierajUzytkownika.CzyUzytkownikJestWychowawcaAsync(idUzytkownika))
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie można usunąć użytkownika, który jest wychowawcą klasy.";
                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            var wynik = await _uzytkownikService.UsunUzytkownika(idUzytkownika);


            if (!wynik.Stan)
            {
                TempData["TypWiadomosci"] = "danger";
                TempData["Wiadomosc"] = wynik.komunikat;

                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }



            TempData["TypWiadomosci"] = "success";
            TempData["Wiadomosc"] = "Użytkownik został usunięty.";


            return RedirectToAction(nameof(ZarzadzajUzytkownikem));
        }
        private async Task<IActionResult?> CzyMozeZarzadzac(ClaimsPrincipal user, string idUzytkownika)
        {
            var wynik = await _pobierajUprawnieniaRoli.CzyMozeWidziecIZarzadzacUzytkownikiemAsync(user, idUzytkownika);
            if (wynik == WidzenieIZarzadzanie.Brak)
            {
                return NotFound();
            }
            if (wynik == WidzenieIZarzadzanie.TylkoWidzenie)
            {
                TempData["TypWiadomosci"] = "info";
                TempData["Wiadomosc"] = "Nie możesz zarządzać tym kontem, bo ma rolę spoza Twojego zakresu.";
                return RedirectToAction(nameof(ZarzadzajUzytkownikem));
            }
            return null;
        }
        private async Task UzupelnijDostepneRoleAsync(SzkieletUzytkownikaViewModel viewModel)
        {
            var role = await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User);

            _mapowanieUzytkownika.MapujDostepneRoleDoIStniejacegoVievModel(viewModel, role);
        }
        private async Task<(List<DaneRoli> RoleSystemowe, List<DaneRoli> PozostaleRole)> PobierzIPodzielRoleAsync()
        {
            var role = await _pobierajUprawnieniaRoli.PobierzRoleZarzadzanePrzezUzytkownikaAsync(User);
            return _roleService.PodzierRoleNaSystemoweIPozostale(User, role);

        }
    }
}
