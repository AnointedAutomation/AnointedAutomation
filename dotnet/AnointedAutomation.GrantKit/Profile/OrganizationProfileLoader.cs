// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// Reads an organization profile from one JSON object. The keys mirror the organization data Candid publishes for
    /// the fields it can prepopulate into a grant application; the kit makes no call to Candid or to any funder. An
    /// unknown key and an invalid value are findings, so an import reports everything to fix at once.
    /// </summary>
    public static class OrganizationProfileLoader
    {
        /// <summary>Reads a profile from a JSON object.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The profile, when the data makes one, and every finding.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="json"/> is blank.</exception>
        /// <exception cref="GrantKitFormatException">An object repeats a key, or text follows the value.</exception>
        /// <exception cref="System.Text.Json.JsonException">The text is not valid JSON.</exception>
        public static ProfileImport FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The organization profile JSON is blank.", nameof(json));
            }

            TemplateNode root = JsonTemplateReader.Read(json);
            List<MappingFinding> findings = new List<MappingFinding>();
            if (root.kind != TemplateNodeKind.Mapping)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.TypeMismatch,
                    FindingSeverity.Error,
                    "An organization profile must be a JSON object.",
                    null,
                    null));
                return new ProfileImport(null, findings);
            }

            string? name = null;
            string? ein = null;
            string? mission = null;
            string? website = null;
            string? phone = null;
            string? email = null;
            string? addressLine = null;
            string? city = null;
            string? state = null;
            string? postalCode = null;
            string? country = null;
            string? contactName = null;
            string? contactEmail = null;
            string? nteeCode = null;
            string? subsection = null;
            int? foundingYear = null;
            int? rulingYear = null;

            for (int i = 0; i < root.Entries.Count; i++)
            {
                string key = root.Entries[i].Key;
                TemplateNode value = root.Entries[i].Value;
                if (string.Equals(key, "name", StringComparison.Ordinal))
                {
                    name = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "ein", StringComparison.Ordinal))
                {
                    ein = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "mission", StringComparison.Ordinal))
                {
                    mission = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "website", StringComparison.Ordinal))
                {
                    website = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "phone", StringComparison.Ordinal))
                {
                    phone = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "email", StringComparison.Ordinal))
                {
                    email = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "address", StringComparison.Ordinal))
                {
                    addressLine = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "city", StringComparison.Ordinal))
                {
                    city = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "state", StringComparison.Ordinal))
                {
                    state = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "postalCode", StringComparison.Ordinal))
                {
                    postalCode = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "country", StringComparison.Ordinal))
                {
                    country = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "contactName", StringComparison.Ordinal))
                {
                    contactName = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "contactEmail", StringComparison.Ordinal))
                {
                    contactEmail = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "nteeCode", StringComparison.Ordinal))
                {
                    nteeCode = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "subsection", StringComparison.Ordinal))
                {
                    subsection = ReadText(key, value, findings);
                }
                else if (string.Equals(key, "foundingYear", StringComparison.Ordinal))
                {
                    foundingYear = ReadYear(key, value, findings);
                }
                else if (string.Equals(key, "rulingYear", StringComparison.Ordinal))
                {
                    rulingYear = ReadYear(key, value, findings);
                }
                else
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.ProfileUnknownField,
                        FindingSeverity.Warning,
                        "Organization profile key '" + key + "' is not one the kit knows.",
                        null,
                        key));
                }
            }

            if (name == null)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.MissingRequired,
                    FindingSeverity.Error,
                    "An organization profile needs a name.",
                    null,
                    "name"));
                return new ProfileImport(null, findings);
            }

            if (ein != null && !IsValidEin(ein))
            {
                findings.Add(new MappingFinding(
                    FindingCodes.ProfileInvalidEin,
                    FindingSeverity.Error,
                    "Employer identification number '" + ein + "' is not nine digits, such as 12-3456789.",
                    null,
                    "ein"));
                ein = null;
            }

            OrganizationProfile profile = new OrganizationProfile(
                name,
                ein,
                mission,
                website,
                phone,
                email,
                addressLine,
                city,
                state,
                postalCode,
                country,
                contactName,
                contactEmail,
                nteeCode,
                subsection,
                foundingYear,
                rulingYear);
            return new ProfileImport(profile, findings);
        }

        private static string? ReadText(string key, TemplateNode node, List<MappingFinding> findings)
        {
            if (node.kind != TemplateNodeKind.Scalar)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.TypeMismatch,
                    FindingSeverity.Warning,
                    "Organization profile field '" + key + "' must be text.",
                    null,
                    key));
                return null;
            }
            if (node.Scalar == null)
            {
                return null;
            }

            string trimmed = node.Scalar.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            return trimmed;
        }

        private static int? ReadYear(string key, TemplateNode node, List<MappingFinding> findings)
        {
            string? text = ReadText(key, node, findings);
            if (text == null)
            {
                return null;
            }

            int year;
            bool whole = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out year);
            if (!whole || year < 1000 || year > 2100)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.TypeMismatch,
                    FindingSeverity.Warning,
                    "Organization profile field '" + key + "' must be a year from 1000 to 2100, not '" + text + "'.",
                    null,
                    key));
                return null;
            }

            return year;
        }

        private static bool IsValidEin(string ein)
        {
            int digits = 0;
            int hyphens = 0;
            for (int i = 0; i < ein.Length; i++)
            {
                char current = ein[i];
                if (current == '-')
                {
                    hyphens++;
                    continue;
                }
                if (current < '0' || current > '9')
                {
                    return false;
                }
                digits++;
            }

            return digits == 9 && hyphens <= 1;
        }
    }
}
