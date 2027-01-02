// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// One service declared in an Android manifest.
    /// </summary>
    internal sealed class AndroidService
    {
        /// <summary>
        /// Creates a service entry.
        /// </summary>
        /// <param name="name">The service name.</param>
        /// <param name="foregroundServiceType">The declared foreground service type, or an empty string.</param>
        public AndroidService(string name, string foregroundServiceType)
        {
            Name = name;
            ForegroundServiceType = foregroundServiceType;
        }

        /// <summary>
        /// The declared foreground service type, or an empty string when the service declares none.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ForegroundServiceType { get; }

        /// <summary>
        /// The service name.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
    }
}
