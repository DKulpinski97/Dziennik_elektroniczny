using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dziennik_szkolny.Tests.Infrastructure.Serwisy.Role
{
    internal class RoleManagerZawodny : RoleManager<IdentityRole>
    {
        public RoleManagerZawodny(IRoleStore<IdentityRole> store, IEnumerable<IRoleValidator<IdentityRole>> validators, ILookupNormalizer normalizer,
            IdentityErrorDescriber errors, ILogger<RoleManager<IdentityRole>> logger)
        : base(store, validators, normalizer, errors, logger) { }

        public override Task<IdentityResult> DeleteAsync(IdentityRole role)
            => Task.FromResult(IdentityResult.Failed());
    }
}
