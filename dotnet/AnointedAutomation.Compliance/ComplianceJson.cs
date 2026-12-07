// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Reads and writes a <see cref="ComplianceRun"/> as indented JSON with enum names.
    /// </summary>
    public static class ComplianceJson
    {
        /// <summary>
        /// The serializer settings shared by both directions: indented output, null members kept, enums as their names
        /// only. Integer enum values are refused, so a hostile value such as <c>99</c> cannot become an undefined member.
        /// </summary>
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            Converters = new List<JsonConverter> { new StringEnumConverter { AllowIntegerValues = false } }
        };

        /// <summary>
        /// Validates a run and writes it as JSON.
        /// </summary>
        /// <param name="run">The run to write.</param>
        /// <returns>The run as JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="run"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The run is not consistent.</exception>
        public static string Serialize(ComplianceRun run)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            run.Validate();
            return JsonConvert.SerializeObject(run, Settings);
        }

        /// <summary>
        /// Reads a run from JSON and validates it before returning it.
        /// </summary>
        /// <param name="json">The JSON text of a run.</param>
        /// <returns>The validated run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The JSON holds no run, or the run is not consistent.</exception>
        public static ComplianceRun Deserialize(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            ComplianceRun? run = JsonConvert.DeserializeObject<ComplianceRun>(json, Settings);
            if (run == null)
            {
                throw new InvalidOperationException("Not a compliance run.");
            }

            run.Validate();
            return run;
        }
    }
}
