// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Data;

namespace AnointedAutomation.Optimization
{
    /// <summary>Compatibility shim. Use <see cref="AnointedAutomation.ETL.JsonFlattener"/>.</summary>
    public static class JsonFlattener
    {
        /// <summary>Builds a single-row <see cref="DataTable"/> from a dictionary.</summary>
        public static DataTable DictionaryToDataTable(Dictionary<string, object?> dict) =>
            AnointedAutomation.ETL.JsonFlattener.DictionaryToDataTable(dict);

        /// <summary>Flattens a JSON object or array string into a dictionary keyed by underscore-joined paths.</summary>
        public static Dictionary<string, object?> FlattenJson(string jsonContent, bool changeCase, bool toUpper) =>
            AnointedAutomation.ETL.JsonFlattener.FlattenJson(jsonContent, changeCase, toUpper);
    }
}
