namespace Dziennik_szkolny.Domain.reguly
{
    public static class ZasadyLogowania
    {
        public const string DozwoloneZnaki =
            "abcdefghijklmnopqrstuvwxyz" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ" +
            "0123456789" +
            "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ" +
            " ._@+-";

        public const string Wzorzec =
            "^[" + DozwoloneZnaki + "]+$";
    }
}
