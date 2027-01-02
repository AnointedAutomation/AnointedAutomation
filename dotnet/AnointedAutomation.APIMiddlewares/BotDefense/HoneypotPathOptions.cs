// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Honeypot route rules: a hit bans the IP.</summary>
    public class HoneypotPathOptions
    {
        /// <summary>The message answered on the first (banning) honeypot hit when <see cref="FirstBanMessage"/> is left empty.</summary>
        public const string DefaultFirstBanMessage = "Thou shalt not covet thy neighbor's credentials. Banned.";

        /// <summary>Gets or sets how long a tripped IP stays banned. Ignored when <see cref="Permanent"/> is true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public TimeSpan BanDuration { get; set; } = TimeSpan.FromHours(24);

        /// <summary>Gets or sets whether the honeypot routes are active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets path prefixes (by segment, case-insensitive, each starting with "/") that are NEVER a honeypot, applied
        /// after the categories and the extra <see cref="Paths"/> and <see cref="FileNames"/>. Use it for the one route
        /// of a category you do serve, for example "/wp-content/uploads".
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public List<string> Exclude { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets extra names that are honeypots as ANY segment of the path, at any depth (for example "secret.txt"
        /// matches /x/secret.txt). A trailing "*" makes it a prefix match. ADDED to the enabled categories.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public List<string> FileNames { get; set; } = new List<string>();

        /// <summary>Gets or sets the message answered on the first honeypot hit, the one that bans. Leave empty for <see cref="DefaultFirstBanMessage"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? FirstBanMessage { get; set; }

        /// <summary>
        /// Gets or sets whether an address inside a known CDN edge range (Cloudflare, Fastly, CloudFront) is never banned.
        /// A CDN edge seen as the client is not the visitor; the real client, read from a trusted forwarded header, is
        /// still banned. On by default.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public bool NeverBanCdnEdges { get; set; } = true;

        /// <summary>
        /// Gets or sets extra CIDR ranges that are never banned. Loopback, private, link-local and carrier-grade NAT
        /// addresses are never banned regardless.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public List<string> NeverBanNetworks { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets extra path prefixes nobody legitimate requests (matched by segment, case-insensitive, each starting
        /// with "/"). These are ADDED to the enabled categories; they never replace them. The list starts empty so
        /// configuration binding appends to it.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<string> Paths { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets whether a tripped IP is banned permanently. When true, <see cref="IBanStore.BanAsync"/> receives
        /// <see cref="TimeSpan.MaxValue"/> (stores must treat it as never expiring) and <see cref="BanDuration"/> is not used.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool Permanent { get; set; }

        /// <summary>
        /// Gets or sets whether the Php category is a honeypot: /phpmyadmin, /cgi-bin, info.php, phpinfo.php, style.php and
        /// zwso.php (common web shells). Off by default: turn it on only when your site serves no PHP.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Php { get; set; }

        /// <summary>
        /// Gets or sets whether the Recon category is a honeypot: /actuator, /debug/default/view, /v2/_catalog, /ecp and
        /// /server-status. Off by default: turn it on only when you serve none of them.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Recon { get; set; }

        /// <summary>Gets or sets the status code the bot sees on the honeypot request (a JSON body carries <see cref="FirstBanMessage"/>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public int ResponseStatus { get; set; } = 403;

        /// <summary>
        /// Gets or sets whether the Secrets category is a honeypot: names ".env*" (prefix match, so .env.local and .env.production
        /// too), ".git", ".aws", ".svn", ".vscode" and ".DS_Store" as ANY path segment. On by default (when <see cref="Enabled"/>).
        /// A ban caused by a hit in this category is the only ban the zip bomb is ever served to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Secrets { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the WordPress category is a honeypot: /wp-admin, /wp-login.php, /xmlrpc.php, /wp-content,
        /// /wp-includes and wlwmanifest.xml. Off by default: turn it on only when your site is not WordPress.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool WordPress { get; set; }

        /// <summary>Gets or sets the expanded size of the zip bomb in bytes (default 512 MiB; about 0.5 MB on the wire).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public long ZipBombExpandedBytes { get; set; } = 512L * 1024 * 1024;

        /// <summary>
        /// Gets or sets how often ANY later request (whatever path it asks for now) from an IP banned by a Secrets-category
        /// honeypot hit is served the zip bomb (<see cref="ZipBomb"/>) instead of the alternating 403 message: 1 in this many
        /// requests (3 = 1 in 3). The default is 0, which keeps the zip bomb off. A manual ban, a ban from another category and the first (banning)
        /// hit never get it.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public int ZipBombOneIn { get; set; } = 0;

        /// <summary>Gets the first-ban message in effect.</summary>
        /// <returns>The configured message, or the default.</returns>
        public string ResolveFirstBanMessage()
        {
            return string.IsNullOrWhiteSpace(FirstBanMessage) ? DefaultFirstBanMessage : FirstBanMessage;
        }
    }
}
