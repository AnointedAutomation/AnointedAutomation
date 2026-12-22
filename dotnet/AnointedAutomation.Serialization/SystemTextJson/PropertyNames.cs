// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Serialization.Naming;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AnointedAutomation.Serialization.SystemTextJson
{
    internal static class PropertyNames
    {
        internal static bool HasExplicitName(JsonPropertyInfo property)
        {
            ICustomAttributeProvider? provider = property.AttributeProvider;
            return provider != null
                && provider.GetCustomAttributes(typeof(JsonPropertyNameAttribute), inherit: true).Length > 0;
        }
    }
}
