using Dziennik_szkolny.Domain.reguly;
using System.ComponentModel.DataAnnotations;

namespace Dziennik_szkolny.Application.Modele
{
    public class Login
    {
        [Required(ErrorMessage = "Login jest wymagany.")]
        [RegularExpression(ZasadyLogowania.Wzorzec, ErrorMessage = "Login zawiera niedozwolone znaki.")]
        public string LoginUzytkownika { get; set; }

        [Required(ErrorMessage = "Hasło jest wymagane.")]
        public string HasloUzytkownika { get; set; }
    }
}
