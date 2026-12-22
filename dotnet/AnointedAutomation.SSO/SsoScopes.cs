// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    public partial class AnointedAutomationOptions
    {
        /// <summary>The scopes that will be requested, in order and without duplicates.</summary>
        /// <returns>openid, then email when requested, then the additional scopes.</returns>
        public IReadOnlyList<string> GetScopes()
        {
            List<string> scopes = new List<string> { AnointedAutomationDefaults.OpenIdScope };
            if (RequestEmail)
            {
                scopes.Add(AnointedAutomationDefaults.EmailScope);
            }
            foreach (string scope in AdditionalScopes.Where(candidate => !scopes.Contains(candidate, StringComparer.Ordinal)))
            {
                scopes.Add(scope);
            }
            return scopes;
        }
    }
}
