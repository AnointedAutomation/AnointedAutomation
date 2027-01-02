// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ScanFileNames;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One personal data field declared in the checkout's data inventory, with where it was declared.
    /// </summary>
    internal sealed class PersonalDataEntry
    {
        /// <summary>
        /// The field the entry describes, for example <c>customer.email</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>
        /// The repository relative path of the inventory file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// The lawful basis the entry declares.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string LawfulBasis { get; set; } = string.Empty;

        /// <summary>
        /// The one based line the entry starts on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public int line { get; set; }

        /// <summary>
        /// Why the field is processed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// How long the field is kept.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string Retention { get; set; } = string.Empty;
    }
}
