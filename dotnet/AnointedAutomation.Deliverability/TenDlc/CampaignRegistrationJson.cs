// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// Reads a <see cref="CampaignRegistration"/> from JSON with the same field names the npm package uses:
    /// camelCase, use case and opt-in method as member names, and no unknown fields. A missing required field, an
    /// unknown field and a value that names no enum member all throw <see cref="JsonException"/>, so a typo in a draft
    /// never silently becomes an empty field.
    /// </summary>
    public static class CampaignRegistrationJson
    {
        private static readonly JsonSerializerOptions Options = CreateOptions();

        /// <summary>Reads a campaign registration from JSON text.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>The registration.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="json"/> is empty or white space.</exception>
        /// <exception cref="JsonException">
        /// The text is not valid JSON, names an unknown field, leaves out a required field, gives a value that names no
        /// use case or opt-in method, or holds a null registration.
        /// </exception>
        public static CampaignRegistration Load(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Campaign registration JSON is required.", nameof(json));
            }

            CampaignRegistration? registration = JsonSerializer.Deserialize<CampaignRegistration>(json, Options);
            if (registration == null)
            {
                throw new JsonException("The campaign registration JSON holds no registration.");
            }
            return registration;
        }

        /// <summary>Builds the strict reader: camelCase names, no unknown fields, enum names.</summary>
        /// <returns>The options; one instance is shared because they are read-only after first use.</returns>
        private static JsonSerializerOptions CreateOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }
    }
}
