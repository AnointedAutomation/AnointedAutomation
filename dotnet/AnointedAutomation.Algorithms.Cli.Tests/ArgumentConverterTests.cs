// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Threading;
using Xunit;

namespace AnointedAutomation.Algorithms.Cli.Tests
{
    /// <summary>
    /// Unit tests for the argument converter: it reads every supported type, and it reads a decimal point the same way on
    /// every machine.
    /// </summary>
    public class ArgumentConverterTests
    {
        /// <summary>
        /// Proves that a fractional argument is read with a dot as the decimal point even when the thread's culture uses a
        /// comma, so the same command line gives the same number everywhere.
        /// </summary>
        [Fact]
        public void ArgumentConverter_InvariantCulture_DecimalPoint()
        {
            CultureInfo original = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                object read = ArgumentConverter.Convert("3.5", typeof(double), "rate");

                Assert.Equal(3.5, Assert.IsType<double>(read));
                object money = ArgumentConverter.Convert("1.25", typeof(decimal), "price");
                Assert.Equal(1.25m, Assert.IsType<decimal>(money));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }
    }
}
