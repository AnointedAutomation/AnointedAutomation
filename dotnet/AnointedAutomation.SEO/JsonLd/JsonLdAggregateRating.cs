// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>AggregateRating</c>. The rating value and the rating count are required and have no defaults.
    /// </summary>
    public sealed class JsonLdAggregateRating
    {
        /// <summary>Creates an aggregate rating.</summary>
        /// <param name="ratingValue">The average rating, between <paramref name="worstRating"/> and <paramref name="bestRating"/>.</param>
        /// <param name="ratingCount">How many ratings the average covers; must be at least 1.</param>
        /// <param name="bestRating">The top of the scale. Required; there is no default.</param>
        /// <param name="worstRating">The bottom of the scale. Required; there is no default.</param>
        /// <exception cref="ArgumentOutOfRangeException">The count is below 1 or the scale is inverted.</exception>
        public JsonLdAggregateRating(double ratingValue, int ratingCount, double bestRating, double worstRating)
        {
            if (ratingCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ratingCount), "An aggregate rating needs at least one rating.");
            }
            if (bestRating <= worstRating)
            {
                throw new ArgumentOutOfRangeException(nameof(bestRating), "bestRating must be greater than worstRating.");
            }
            RatingValue = ratingValue;
            RatingCount = ratingCount;
            BestRating = bestRating;
            WorstRating = worstRating;
        }

        /// <summary>The top of the rating scale.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public double BestRating { get; }

        /// <summary>How many ratings the average covers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int RatingCount { get; }

        /// <summary>The average rating.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public double RatingValue { get; }

        /// <summary>The bottom of the rating scale.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public double WorstRating { get; }

        /// <summary>Validates that the average sits on the declared scale.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (RatingValue < WorstRating || RatingValue > BestRating)
            {
                report.Add(new SeoFinding("jsonld.rating.value.outOfRange", SeoSeverity.Error, "The rating value must sit between worstRating and bestRating.", RatingValue.ToString(CultureInfo.InvariantCulture)));
            }
            return report;
        }

        /// <summary>Writes the rating's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "AggregateRating";
            target["ratingValue"] = RatingValue;
            target["ratingCount"] = RatingCount;
            target["bestRating"] = BestRating;
            target["worstRating"] = WorstRating;
        }
    }
}
