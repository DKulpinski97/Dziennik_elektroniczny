using System.ComponentModel.DataAnnotations;

namespace Dziennik_szkolny.ViewModel.Uzytkownik
{
    public class ZmianaWlasnegoHaslaViewModel
    {
        [Display(Name = "Obecne hasło")]
        [Required(ErrorMessage = "Obecne hasło jest wymagane.")]
        [DataType(DataType.Password)]
        public string ObecneHaslo { get; set; }

        [Display(Name = "Nowe hasło")]
        [Required(ErrorMessage = "Nowe hasło jest wymagane.")]
        [DataType(DataType.Password)]
        public string NoweHaslo { get; set; }

        [Display(Name = "Powtórz nowe hasło")]
        [Required(ErrorMessage = "Powtórzenie nowego hasła jest wymagane.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NoweHaslo), ErrorMessage = "Powtórzone hasło nie zgadza się z nowym hasłem.")]
        public string PotwierdzNoweHaslo { get; set; }
    }
}
