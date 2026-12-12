// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The names a mask writes for a category: <c>EMAIL</c> in a placeholder such as <c>[EMAIL_1]</c> and
    /// <c>email</c> in a label such as <c>[REDACTED:email]</c>. The two forms always agree, so a mask never names one
    /// category in a placeholder and another in a label.
    /// </summary>
    internal static class MaskingNames
    {
        /// <summary>Upper-cases a category name and joins a two-word name with an underscore.</summary>
        /// <param name="category">The category. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <returns>The name, for example <c>SSN</c> or <c>PASTORAL_NOTE</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="category"/> is <see cref="RedactionCategory.None"/>.</exception>
        internal static string Upper(RedactionCategory category)
        {
            switch (category)
            {
                case RedactionCategory.Email:
                    return "EMAIL";
                case RedactionCategory.Phone:
                    return "PHONE";
                case RedactionCategory.SocialSecurityNumber:
                    return "SSN";
                case RedactionCategory.PersonName:
                    return "NAME";
                case RedactionCategory.StreetAddress:
                    return "ADDRESS";
                case RedactionCategory.PastoralNote:
                    return "PASTORAL_NOTE";
                case RedactionCategory.CounselingNote:
                    return "COUNSELING_NOTE";
                case RedactionCategory.Custom:
                    return "SENSITIVE";
                case RedactionCategory.None:
                default:
                    throw new ArgumentException("A mask never names the undetermined category.", nameof(category));
            }
        }

        /// <summary>Writes the lower-case label form of a category name.</summary>
        /// <param name="category">The category. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <returns>The name, for example <c>email</c> or <c>pastoral_note</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="category"/> is <see cref="RedactionCategory.None"/>.</exception>
        internal static string Lower(RedactionCategory category)
        {
            return Upper(category).ToLowerInvariant();
        }
    }
}
