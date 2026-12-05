// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;

namespace AnointedAutomation.SSO.Owin
{
    /// <summary>
    /// Turns a setting that is nullable on the options classes (so config binding can leave it unset) into the
    /// non-null value the code needs. net472 has no nullable flow attributes, so <c>Validate()</c> cannot tell the
    /// compiler that it already rejected null; this does the check where the value is used.
    /// </summary>
    internal static class AnointedRequiredSetting
    {
        /// <summary>
        /// Returns the setting when it holds text.
        /// </summary>
        /// <param name="value">The setting value.</param>
        /// <param name="settingName">The setting's name, for example <c>AnointedAutomationOptions.ClientId</c>.</param>
        /// <returns>The value, never null or blank.</returns>
        /// <exception cref="InvalidOperationException">The setting is missing or blank.</exception>
        internal static string Text(string? value, string settingName)
        {
            if (value == null || string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(settingName + " is required.");
            }
            return value;
        }
    }
}
