// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.PackageScan.Tests
{
    /// <summary>Unit tests for <see cref="NetworkEndpoint"/> validation and properties.</summary>
    public class NetworkEndpointTests
    {
        /// <summary>Proves that an empty host is rejected.</summary>
        [Fact]
        public void Constructor_EmptyHost_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new NetworkEndpoint(EndpointKind.Literal, string.Empty, "index.js", 1));

            Assert.Equal("host", error.ParamName);
        }

        /// <summary>Proves that line zero is rejected and a null line is accepted.</summary>
        [Fact]
        public void Constructor_LineBoundary_Validates()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new NetworkEndpoint(EndpointKind.Literal, "example.invalid", "index.js", 0));
            Assert.Equal("line", error.ParamName);

            NetworkEndpoint withoutLine = new NetworkEndpoint(EndpointKind.Dynamic, "example.invalid", "index.js", null);
            Assert.Null(withoutLine.Line);
        }

        /// <summary>Proves that an endpoint keeps the host, file, line and kind it was given.</summary>
        [Fact]
        public void Constructor_ValidArguments_KeepsValues()
        {
            NetworkEndpoint endpoint = new NetworkEndpoint(EndpointKind.Decoded, "collector.example.invalid", "index.js", 12);

            Assert.Equal(EndpointKind.Decoded, endpoint.Kind);
            Assert.Equal("collector.example.invalid", endpoint.Host);
            Assert.Equal("index.js", endpoint.FilePath);
            Assert.Equal(12, endpoint.Line);
        }
    }
}
