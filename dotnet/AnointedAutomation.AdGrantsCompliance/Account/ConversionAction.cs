// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>
    /// One conversion action: the name and type the export shows, the category it is filed in and whether the account
    /// counts it in Conversions. A page view, a visit or the time on site does not qualify for the program, so how an
    /// action is named and filed decides whether it passes.
    /// </summary>
    public sealed class ConversionAction
    {
        /// <summary>Creates a conversion action.</summary>
        /// <param name="Name">The action name as the export shows it. Not null or blank.</param>
        /// <param name="Type">The action type as the export names it, or null when the export does not say.</param>
        /// <param name="Category">The category the export names, for example Other or Purchase. Not null or blank.</param>
        /// <param name="status">The served state. The constructor defaults to Enabled because an export that lists an action reports it as enabled.</param>
        /// <param name="includeInConversions">True when the account counts the action in Conversions. A new action is counted, so that is the default.</param>
        /// <exception cref="ArgumentException">The name or the category is null or blank.</exception>
        public ConversionAction(
            string Name,
            string? Type,
            string Category,
            EntityStatus status = EntityStatus.Enabled,
            bool includeInConversions = true)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A conversion action needs a name.", nameof(Name));
            }
            if (string.IsNullOrWhiteSpace(Category))
            {
                throw new ArgumentException("A conversion action needs a category.", nameof(Category));
            }

            this.Name = Name;
            this.Type = string.IsNullOrWhiteSpace(Type) ? null : Type.Trim();
            this.Category = Category.Trim();
            this.status = status;
            this.includeInConversions = includeInConversions;
        }

        /// <summary>The category the export names, for example Other or Purchase.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Category { get; }

        /// <summary>True when the account counts the action in Conversions.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool includeInConversions { get; }

        /// <summary>True when the export reports the action as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>True when the action is filed in the <c>Other</c> category, compared without case or spaces.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool IsInOtherCategory
        {
            get { return string.Equals(this.Category.Trim(), "Other", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>The action name as the export shows it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>The served state. The constructor defaults to <see cref="EntityStatus.Enabled"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public EntityStatus status { get; }

        /// <summary>The action type as the export names it, or null when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Type { get; }
    }
}
