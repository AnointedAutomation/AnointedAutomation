// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DocumentProcessing.Tests
{

    /// <summary>
    /// A converter that succeeds with null to test the InvalidOperationException path.
    /// </summary>
    internal sealed class NullConverter : IFieldConverter
    {
        public ConversionResult Convert(string text)
        {
            return ConversionResult.Success(null!);
        }
    }
}
