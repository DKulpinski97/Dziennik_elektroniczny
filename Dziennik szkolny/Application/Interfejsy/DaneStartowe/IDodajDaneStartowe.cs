using Dziennik_szkolny.Domain.KlasyPomocnicze;
using Microsoft.Extensions.Options;

namespace Dziennik_szkolny.Application.Interfejsy.DaneStartowe
{
    public interface IDodajDaneStartowe
    {
        Task DodajDaneStartoweAsync(bool development, IOptions<SuperAdminOptions>? daneSuperAdmin);
    }
}
