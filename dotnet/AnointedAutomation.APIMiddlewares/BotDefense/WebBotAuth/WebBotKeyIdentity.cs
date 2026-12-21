// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>The optional JWK key identifier and algorithm.</summary>
    /// <param name="Kid">The key identifier.</param>
    /// <param name="Alg">The algorithm advertised by the directory.</param>
    public readonly record struct WebBotKeyIdentity(string? Kid, string? Alg);
}
