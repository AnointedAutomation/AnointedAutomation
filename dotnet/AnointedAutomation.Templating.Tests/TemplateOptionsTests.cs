// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Templating;
using Xunit;

namespace AnointedAutomation.Templating.Tests
{
    /// <summary>
    /// Proves <see cref="TemplateOptions"/> accepts the nesting depth boundaries [1, 64], refuses values outside
    /// them and refuses an unknown output mode, and stores every value it accepts.
    /// </summary>
    public sealed class TemplateOptionsTests
    {
        /// <summary>
        /// The lower boundary of the nesting depth, 1, is accepted and stored.
        /// </summary>
        [Fact]
        public void Ctor_Depth1_Valid()
        {
            TemplateOptions options = new TemplateOptions(1, false, TemplateOutputMode.PlainText);

            Assert.Equal(1, options.MaxNestingDepth);
        }

        /// <summary>
        /// The upper boundary of the nesting depth, 64, is accepted and stored.
        /// </summary>
        [Fact]
        public void Ctor_Depth64_Valid()
        {
            TemplateOptions options = new TemplateOptions(64, false, TemplateOutputMode.Html);

            Assert.Equal(64, options.MaxNestingDepth);
        }

        /// <summary>
        /// One above the upper boundary, 65, throws ArgumentOutOfRangeException naming the parameter and value.
        /// </summary>
        [Fact]
        public void Ctor_Depth65_Throws()
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new TemplateOptions(65, false, TemplateOutputMode.PlainText));

            Assert.Equal("maxNestingDepth", exception.ParamName);
            Assert.Contains("65", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// One below the lower boundary, 0, throws ArgumentOutOfRangeException naming the parameter and value.
        /// </summary>
        [Fact]
        public void Ctor_DepthZero_Throws()
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new TemplateOptions(0, false, TemplateOutputMode.PlainText));

            Assert.Equal("maxNestingDepth", exception.ParamName);
            Assert.Contains("0", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// An output mode that is not PlainText or Html throws ArgumentOutOfRangeException naming the parameter.
        /// </summary>
        [Fact]
        public void Ctor_InvalidOutputMode_Throws()
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new TemplateOptions(4, false, (TemplateOutputMode)5));

            Assert.Equal("outputMode", exception.ParamName);
        }

        /// <summary>
        /// Every accepted option is stored unchanged.
        /// </summary>
        [Fact]
        public void Ctor_Valid_StoresValues()
        {
            TemplateOptions options = new TemplateOptions(7, true, TemplateOutputMode.Html);

            Assert.Equal(7, options.MaxNestingDepth);
            Assert.True(options.Strict);
            Assert.Equal(TemplateOutputMode.Html, options.OutputMode);
        }
    }
}
