// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.SSO.Owin
{
    /// <summary>What the "Sign in with Anointed Automation" button links to and how it reads.</summary>
    public class AnointedSignInButtonOptions
    {
        /// <summary>When set, the built-in inline look is dropped so your CSS owns the button.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? CssClass { get; set; }

        /// <summary>The button text. Default "Sign in with Anointed Automation".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Label { get; set; } = AnointedAutomationDefaults.SignInLabel;

        /// <summary>Optional local path (<c>/account</c>) to land on after sign-in. Your start route must check it again.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? ReturnTo { get; set; }

        /// <summary>The query parameter that carries <see cref="ReturnTo"/>. Default <c>returnTo</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string ReturnToParam { get; set; } = AnointedAutomationDefaults.ReturnToParam;

        /// <summary>
        /// Required. Your server's start route (the action that challenges the Anointed scheme), as a root-relative
        /// path (<c>/auth/anointed/start</c>) or an absolute http(s) URL. The MVC and Web Forms helpers also resolve <c>~/</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? StartUrl { get; set; }
    }
}
