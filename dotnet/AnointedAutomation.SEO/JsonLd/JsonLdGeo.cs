// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>A schema.org <c>GeoCoordinates</c> pair.</summary>
    public sealed class JsonLdGeo
    {
        /// <summary>Creates a coordinate pair.</summary>
        /// <param name="latitude">Latitude in decimal degrees, between -90 and 90.</param>
        /// <param name="longitude">Longitude in decimal degrees, between -180 and 180.</param>
        /// <exception cref="ArgumentOutOfRangeException">A coordinate is outside its range.</exception>
        public JsonLdGeo(double latitude, double longitude)
        {
            if (latitude < -90 || latitude > 90)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
            }
            if (longitude < -180 || longitude > 180)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");
            }
            Latitude = latitude;
            Longitude = longitude;
        }

        /// <summary>Latitude in decimal degrees.</summary>
        public double Latitude { get; }

        /// <summary>Longitude in decimal degrees.</summary>
        public double Longitude { get; }

        /// <summary>Writes the coordinates, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "GeoCoordinates";
            target["latitude"] = Latitude;
            target["longitude"] = Longitude;
        }
    }
}
