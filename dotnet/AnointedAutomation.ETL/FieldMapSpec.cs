// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>One DataMapper field mapping declaration used by a transformation step.</summary>
    internal sealed class FieldMapSpec
    {
        public FieldMapSpec(string source, string target, IValueConverter? converter, JsonNode? defaultValue)
        {
            Source = source;
            Target = target;
            Converter = converter;
            DefaultValue = defaultValue;
        }

        public IValueConverter? Converter { get; }

        public JsonNode? DefaultValue { get; }

        public string Source { get; }

        public string Target { get; }
    }
}
