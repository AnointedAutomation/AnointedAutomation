// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// One public key from an agent's key directory: a JWK reduced to what signature verification needs. Every
    /// member mirrors the wire name of its JWK field, so the C# name is PascalCase and the JSON name is not derived
    /// from it.
    /// </summary>
    public sealed class WebBotAuthKey
    {
        /// <summary>Creates a key from JWK members.</summary>
        /// <param name="kty">The key type, for example EC, RSA or OKP.</param>
        /// <param name="crv">The curve for EC and OKP keys.</param>
        /// <param name="x">The X coordinate (EC) or public key (OKP), base64url.</param>
        /// <param name="y">The Y coordinate for EC keys, base64url.</param>
        /// <param name="n">The RSA modulus, base64url.</param>
        /// <param name="e">The RSA exponent, base64url.</param>
        /// <param name="identity">The optional key id and algorithm.</param>
        public WebBotAuthKey(string kty, string? crv, string? x, string? y, string? n, string? e, WebBotKeyIdentity identity)
        {
            Kty = kty;
            Crv = crv;
            X = x;
            Y = y;
            N = n;
            E = e;
            Kid = identity.Kid;
            Alg = identity.Alg;
        }

        /// <summary>The algorithm the directory says this key uses, when it says.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? Alg { get; }

        /// <summary>The curve for EC and OKP keys.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Crv { get; }

        /// <summary>The RSA exponent, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? E { get; }

        /// <summary>The key id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? Kid { get; }

        /// <summary>The key type: EC, RSA or OKP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Kty { get; }

        /// <summary>The RSA modulus, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? N { get; }

        /// <summary>The X coordinate (EC) or public key (OKP), base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? X { get; }

        /// <summary>The Y coordinate for EC keys, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Y { get; }

        /// <summary>Reads one JWK from JSON.</summary>
        /// <param name="json">The JWK object.</param>
        /// <returns>The key, or null when it has no usable key type.</returns>
        public static WebBotAuthKey? FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            string? kty = ReadString(json, "kty");
            if (kty == null || kty.Length == 0)
            {
                return null;
            }
            return new WebBotAuthKey(
                kty,
                ReadString(json, "crv"),
                ReadString(json, "x"),
                ReadString(json, "y"),
                ReadString(json, "n"),
                ReadString(json, "e"),
                new WebBotKeyIdentity(ReadString(json, "kid"), ReadString(json, "alg")));
        }

        private static string? ReadString(JsonElement json, string name)
        {
            JsonElement value;
            return json.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
    }
}
