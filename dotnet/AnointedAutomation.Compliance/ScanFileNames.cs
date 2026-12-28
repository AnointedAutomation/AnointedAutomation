// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    internal static class ScanFileNames
    {
        /// <summary>
        /// The suffix a sample C# source file carries in this repository, so a fixture never sits in a checkout as a
        /// real <c>.cs</c> file that the library logging guard would read.
        /// </summary>
        internal const string CsTextSuffix = ".cs.txt";
    }
}
