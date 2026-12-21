// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

namespace AnointedAutomation.APIMiddleware.Objects
{
    /// <summary>
    /// Represents a banned IP address with IPv4 and IPv6 information.
    /// </summary>
    public class BannedIP
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BannedIP"/> class.
        /// </summary>
        public BannedIP()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BannedIP"/> class with IP addresses only.
        /// </summary>
        /// <param name="ipv4">The IPv4 address.</param>
        /// <param name="ipv6">The IPv6 address.</param>
        public BannedIP(string? ipv4, string? ipv6)
        {
            this.Ipv4 = ipv4;
            this.Ipv6 = ipv6;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BannedIP"/> class with full details.
        /// </summary>
        /// <param name="id">The unique identifier for the banned IP record.</param>
        /// <param name="ipv4">The IPv4 address.</param>
        /// <param name="ipv6">The IPv6 address.</param>
        /// <param name="reason">The reason for banning the IP.</param>
        public BannedIP(string? id, string? ipv4, string? ipv6, string? reason)
        {
            this._id = id;
            this.Ipv4 = ipv4;
            this.Ipv6 = ipv6;
            this.Reason = reason;
        }

        /// <summary>
        /// Gets or sets when the ban ends. Null means the ban is permanent.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public System.DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets the IPv4 address.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Ipv4 { get; set; }

        /// <summary>
        /// Gets or sets the IPv6 address.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Ipv6 { get; set; }

        /// <summary>
        /// Gets or sets the reason for banning the IP.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Reason { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the banned IP record.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? _id { get; set; }
    }
}
