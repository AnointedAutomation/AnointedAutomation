// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
namespace AnointedAutomation.SSO.Owin
{
    /// <summary>
    /// Fixed facts about the Anointed Automation OpenID Connect provider and the defaults this package uses.
    /// </summary>
    public static partial class AnointedAutomationDefaults
    {
        /// <summary>The default OWIN authentication type (scheme) name.</summary>
        public const string AuthenticationType = "Anointed";

        /// <summary>The query parameter the sign-in button adds for the return path.</summary>
        public const string ReturnToParam = "returnTo";

        /// <summary>The default sign-in button label.</summary>
        public const string SignInLabel = "Sign in with Anointed Automation";

        /// <summary>The member of the <c>events</c> claim that marks a back-channel Logout Token.</summary>
        public static readonly string BackchannelLogoutEvent =
            new System.Resources.ResourceManager("SignInValues", typeof(AnointedAutomationDefaults).Assembly)
                .GetString(nameof(BackchannelLogoutEvent), System.Globalization.CultureInfo.InvariantCulture)
            ?? throw new System.Resources.MissingManifestResourceException(nameof(BackchannelLogoutEvent));

        /// <summary>The brand mark shown on the sign-in button.</summary>
        public static readonly string LogoUrl =
            new System.Resources.ResourceManager("SignInValues", typeof(AnointedAutomationDefaults).Assembly)
                .GetString(nameof(LogoUrl), System.Globalization.CultureInfo.InvariantCulture)
            ?? throw new System.Resources.MissingManifestResourceException(nameof(LogoUrl));
    }
}
