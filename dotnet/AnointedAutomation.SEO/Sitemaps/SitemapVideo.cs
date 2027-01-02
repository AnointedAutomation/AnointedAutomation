// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

    /// <summary>One video of a URL entry (the video sitemap extension).</summary>
    public sealed class SitemapVideo
    {
        /// <summary>Creates a video entry with the three fields the video extension requires.</summary>
        /// <param name="thumbnailLoc">Absolute thumbnail URL. Not null or empty.</param>
        /// <param name="title">Video title. Not null or empty.</param>
        /// <param name="description">Video description. Not null or empty.</param>
        /// <exception cref="ArgumentException">A required field is null or empty.</exception>
        public SitemapVideo(string thumbnailLoc, string title, string description)
        {
            if (string.IsNullOrWhiteSpace(thumbnailLoc))
            {
                throw new ArgumentException("A video needs a thumbnail loc.", nameof(thumbnailLoc));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A video needs a title.", nameof(title));
            }
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("A video needs a description.", nameof(description));
            }
            ThumbnailLoc = thumbnailLoc;
            Title = title;
            Description = description;
        }

        /// <summary>Absolute URL of the video file, when the player does not stream it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ContentLoc { get; set; }

        /// <summary>Video description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Description { get; }

        /// <summary>Duration in seconds (1 to 28800), when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int? durationSeconds { get; set; }

        /// <summary>Absolute URL of the player page, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? PlayerLoc { get; set; }

        /// <summary>Publication date, when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public DateTimeOffset? publicationDate { get; set; }

        /// <summary>Absolute thumbnail URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ThumbnailLoc { get; }

        /// <summary>Video title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Title { get; }
    }
}
