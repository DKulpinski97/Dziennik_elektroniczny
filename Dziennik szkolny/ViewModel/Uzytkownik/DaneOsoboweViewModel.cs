using System.ComponentModel.DataAnnotations;

namespace Dziennik_szkolny.ViewModel.Uzytkownik
{
    public class DaneOsoboweViewModel
    {
        [Display(Name = "E-mail")]
        public string Email { get; set; }

        [Display(Name = "Imię")]
        public string Imie { get; set; }

        public string Nazwisko { get; set; }

        [Display(Name = "PESEL")]
        public string Pesel { get; set; }

        public string Telefon { get; set; }

        public string Miasto { get; set; }

        public string Ulica { get; set; }

        [Display(Name = "Numer mieszkania")]
        public string NrMieszkania { get; set; }

        public List<string>? PosiadaneRole { get; set; } = new();
    }
}
