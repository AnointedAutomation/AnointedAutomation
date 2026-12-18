// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.SEO.WellKnown
{
    /// <summary>
    /// The fixed paths and content types of the discovery files this kit builds. Each is registered in the IANA
    /// <c>well-known-uris</c> registry: <c>security.txt</c> by RFC 9116 (permanent, IETF), <c>change-password</c> by the
    /// W3C "A Well-Known URL for Changing Passwords" (provisional, W3C) and <c>api-catalog</c> by RFC 9727 (permanent,
    /// IETF).
    /// </summary>
    public static class WellKnownPaths
    {
        /// <summary>The path of the API catalog (RFC 9727 section 3).</summary>
        public const string ApiCatalog = Prefix + "api-catalog";

        /// <summary>
        /// The media type to serve <see cref="ApiCatalog"/> with, including the profile parameter RFC 9727 section 3 asks
        /// for, so the serving layer can pass it as the <c>Content-Type</c> header unchanged.
        /// </summary>
        public const string ApiCatalogContentType =
            "application/linkset+json; profile=\"https://www.rfc-editor.org/info/rfc9727\"";

        /// <summary>
        /// The path a client calls to change the password (W3C "A Well-Known URL for Changing Passwords", provisional).
        /// </summary>
        public const string ChangePassword = Prefix + "change-password";

        /// <summary>
        /// The directory every discovery file sits in, so each path is written in one place and a path cannot drift from
        /// the others.
        /// </summary>
        private const string Prefix = "/.well-known/";

        /// <summary>The path of the security contact file (RFC 9116 section 3).</summary>
        public const string SecurityTxt = Prefix + "security.txt";

        /// <summary>The media type to serve <see cref="SecurityTxt"/> with (RFC 9116 section 3).</summary>
        public const string SecurityTxtContentType = "text/plain; charset=utf-8";
    }
}
