// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Diagnostics.CodeAnalysis;

namespace AnointedAutomation.SSO
{

    /// <summary>The outcome of validating a Logout Token.</summary>
    public class AnointedLogoutValidationResult
    {
        /// <summary>The first rule that failed when not valid (for your logs, never for the caller); otherwise null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Error { get; private set; }

        /// <summary>Whether the token passed every rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [MemberNotNullWhen(true, nameof(Logout))]
        [MemberNotNullWhen(false, nameof(Error))]
        public bool IsValid { get; private set; }

        /// <summary>The validated logout when <see cref="IsValid"/>; otherwise null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public AnointedLogout? Logout { get; private set; }

        /// <summary>A failed result.</summary>
        /// <param name="error">The rule that failed.</param>
        /// <returns>An invalid result.</returns>
        public static AnointedLogoutValidationResult Failure(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                throw new ArgumentException("An error description is required.", nameof(error));
            }
            return new AnointedLogoutValidationResult { IsValid = false, Error = error };
        }

        /// <summary>A successful result.</summary>
        /// <param name="logout">The validated logout.</param>
        /// <returns>A valid result.</returns>
        public static AnointedLogoutValidationResult Success(AnointedLogout logout)
        {
            if (logout == null)
            {
                throw new ArgumentNullException(nameof(logout));
            }
            return new AnointedLogoutValidationResult { IsValid = true, Logout = logout };
        }
    }
}
