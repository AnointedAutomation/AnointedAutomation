// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;

namespace AnointedAutomation.APIMiddleware
{
    /// <summary>
    /// Options for <see cref="InvalidEndpointTrackerMiddleware"/>. Nothing has a default: every value must be set
    /// (for example from configuration) and <see cref="Validate"/> throws at startup when one is missing or unusable.
    /// </summary>
    public class InvalidEndpointTrackerOptions
    {
        /// <summary>The configuration section name for binding these options.</summary>
        public const string SectionName = "InvalidEndpointTracker";

        /// <summary>
        /// Gets or sets the length of the sliding window. Only failures inside the last window count toward a ban;
        /// older ones are forgotten.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TimeSpan AttemptWindow { get; set; }

        /// <summary>
        /// Gets or sets the name of the authentication cookie. A 401 or 403 reply to a request that carried this
        /// cookie, or an Authorization header, is not counted: the caller was signed in, not probing.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? AuthCookieName { get; set; }

        /// <summary>Gets or sets how long the first ban of an IP lasts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan BanDuration { get; set; }

        /// <summary>Alias for <see cref="TimeProvider"/>.</summary>
        public TimeProvider? Clock { get => TimeProvider; set => TimeProvider = value; }

        /// <summary>Alias for <see cref="TimeProvider"/>.</summary>
        public TimeProvider? clock { get => TimeProvider; set => TimeProvider = value; }

        /// <summary>Gets or sets how many failures inside one window ban the IP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MaxAttemptsPerWindow { get; set; }

        /// <summary>
        /// Gets or sets the longest an escalated ban may last. An IP's offense history is forgotten once twice this
        /// long has passed since its last ban.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public TimeSpan MaxBanDuration { get; set; }

        /// <summary>
        /// Gets or sets the factor applied to the ban length for each repeat ban of the same IP. 1 means no escalation.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public double RepeatBanMultiplier { get; set; }

        /// <summary>
        /// Gets or sets the clock used for attempts, pruning, sweeps and offense tracking. Null defaults to
        /// <see cref="TimeProvider.System"/>.
        /// </summary>
        public TimeProvider? TimeProvider { get; set; }

        /// <summary>
        /// Throws when the options cannot work, so a bad configuration crashes at startup.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when a value is missing or out of range.</exception>
        public void Validate()
        {
            if (AttemptWindow <= TimeSpan.Zero)
            {
                throw new InvalidOperationException($"{SectionName}:AttemptWindow must be set to a positive duration.");
            }
            if (MaxAttemptsPerWindow < 1)
            {
                throw new InvalidOperationException($"{SectionName}:MaxAttemptsPerWindow must be set to 1 or more.");
            }
            // The call throws when the cookie name is missing, so it is the check.
            _ = RequireAuthCookieName();
            if (BanDuration <= TimeSpan.Zero)
            {
                throw new InvalidOperationException($"{SectionName}:BanDuration must be set to a positive duration.");
            }
            if (double.IsNaN(RepeatBanMultiplier) || double.IsInfinity(RepeatBanMultiplier) || RepeatBanMultiplier < 1)
            {
                throw new InvalidOperationException($"{SectionName}:RepeatBanMultiplier must be set to 1 (no escalation) or more.");
            }
            if (MaxBanDuration < BanDuration)
            {
                throw new InvalidOperationException($"{SectionName}:MaxBanDuration must be set and at least BanDuration.");
            }
        }

        /// <summary>
        /// Returns the authentication cookie name, throwing when it has not been set.
        /// </summary>
        /// <returns>The cookie name.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the name is missing or blank.</exception>
        internal string RequireAuthCookieName()
        {
            string? name = AuthCookieName;
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException($"{SectionName}:AuthCookieName must be set to the name of the authentication cookie.");
            }
            return name;
        }
    }
}
