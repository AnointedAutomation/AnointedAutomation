// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// One kind of data an organization holds, with a name a person reads, a short description and the rule the policy
    /// gives it. A forbidden class is listed under "Data we never enter" and an allowed class under "Scope".
    /// </summary>
    /// <remarks>
    /// A <see cref="DataClassRule.Unknown"/> rule means the organization has not decided yet. This type allows it so the
    /// option set reports the problem once, and <see cref="PolicyOptions"/> refuses it, so a policy never goes out with
    /// an undecided class.
    /// </remarks>
    public sealed class DataClass
    {
        /// <summary>Creates one data class.</summary>
        /// <param name="name">The short name a person reads. Not null or blank.</param>
        /// <param name="description">One sentence that says which data this is. Not null or blank.</param>
        /// <param name="rule">What the policy allows with this data.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="description"/> is blank.</exception>
        public DataClass(string name, string description, DataClassRule rule)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A data class needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("A data class needs a description, so a reader knows which data it covers.", nameof(description));
            }

            this.Name = name.Trim();
            this.Description = description.Trim();
            this.Rule = rule;
        }

        /// <summary>One sentence that says which data this is.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Description { get; }

        /// <summary>The short name a person reads.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>What the policy allows with this data.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DataClassRule Rule { get; }
    }
}
