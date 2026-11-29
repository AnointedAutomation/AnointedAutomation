// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnointedAutomation.Objects.Tests
{
    /// <summary>Deserialization helpers for the tests: a missing or null result fails the test instead of flowing on as null.</summary>
    internal static class TestJson
    {
        /// <summary>Deserializes <paramref name="json"/> into <typeparamref name="T"/>, throwing when the result is null.</summary>
        public static T Deserialize<T>(string json) where T : class
        {
            T? value = JsonConvert.DeserializeObject<T>(json);
            if (value == null)
            {
                throw new InvalidOperationException("The JSON deserialized to null for " + typeof(T).Name + ".");
            }

            return value;
        }

        /// <summary>Selects the token at <paramref name="path"/> in <paramref name="json"/> and converts it to <typeparamref name="T"/>, throwing when it is missing or null.</summary>
        public static T ToObjectAt<T>(string json, string path) where T : class
        {
            JToken? token = JObject.Parse(json).SelectToken(path);
            if (token == null)
            {
                throw new InvalidOperationException("The JSON has no token at '" + path + "'.");
            }

            T? value = token.ToObject<T>();
            if (value == null)
            {
                throw new InvalidOperationException("The token at '" + path + "' converted to null for " + typeof(T).Name + ".");
            }

            return value;
        }
    }
}
