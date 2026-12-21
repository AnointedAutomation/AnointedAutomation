// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using Xunit;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Moq;
using System.Collections.Generic;
using System.Net;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace AnointedAutomation.APIMiddlewares.Tests.Utility
{
    [Collection("Sequential")]
    public sealed class ApiUtilityTests : IDisposable
    {
        public ApiUtilityTests()
        {
            TrustedProxySetting.Reset();
        }

        public void Dispose()
        {
            TrustedProxySetting.Reset();
        }

        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithEmptyXForwardedFor_UsesRemoteIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "203.0.113.30";

            httpContext.Request.Headers["X-Forwarded-For"] = "";
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIP);

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );

            var controllerMock = new Mock<ControllerBase>();

            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);

            // Assert
            Assert.Equal(expectedIP, resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithIPv6Address_ReturnsIPv6()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIPv6 = "2001:db8::2";

            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIPv6);

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );

            var controllerMock = new Mock<ControllerBase>();

            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);

            // Assert
            Assert.Equal(expectedIPv6, resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithLocalhost_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("::1");

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );

            // Create a mockable controller context
            var controllerMock = new Mock<ControllerBase>();

            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);

            // Assert
            Assert.Equal("198.51.100.255", resultIP);
        }

        /// <summary>
        /// The controller-filter entry point walks the same trusted forwarded chain and also returns the original
        /// client rather than the nearest proxy. Without this the MVC-level check would attribute a visitor to the
        /// proxy address while the middleware used the real client, so a ban applied in one place would not apply in
        /// the other and an attacker blocked by name would still be served.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithMultipleXForwardedFor_ReturnsFirst()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string firstIP = "203.0.113.20";

            // The peer and the later hop are the trusted proxies, so the first (client) hop is the answer.
            TrustedProxySetting.Configure(new string[] { "198.51.100.0/24", "203.0.113.21/32" });
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.201");
            httpContext.Request.Headers["X-Forwarded-For"] = new StringValues(new[] { firstIP, "203.0.113.21" });

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );

            var controllerMock = new Mock<ControllerBase>();

            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);

            // Assert
            Assert.Equal(firstIP, resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithNullRemoteIpAddress_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = null;

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );

            var controllerMock = new Mock<ControllerBase>();

            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);

            // Assert
            // FIXED: Now consistent with HttpContext overload - returns default IP instead of null
            Assert.Equal("198.51.100.255", resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithoutXForwardedFor_UsesRemoteIpAddress()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "198.51.100.2";
            
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIP);
            
            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );
            
            // Create a mockable controller context
            var controllerMock = new Mock<ControllerBase>();
            
            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );
            
            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);
            
            // Assert
            Assert.Equal(expectedIP, resultIP);
        }

        /// <summary>
        /// The controller-filter entry point resolves the client from the forwarded-for header in exactly the same way
        /// as the plain request entry point, again requiring the immediate peer to be a trusted proxy. Two paths to
        /// the same answer matter because a controller check and a middleware check that disagree would either block
        /// one request twice or let the same attacker through one of the two doors.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromActionContext_WithXForwardedFor_ReturnsCorrectIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "203.0.113.2";

            TrustedProxySetting.Configure(new string[] { "198.51.100.0/24" });
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.201");
            httpContext.Request.Headers["X-Forwarded-For"] = expectedIP;
            
            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
            );
            
            // Create a mockable controller context
            var controllerMock = new Mock<ControllerBase>();
            
            var actionExecutingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controllerMock.Object
            );
            
            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(actionExecutingContext);
            
            // Assert
            Assert.Equal(expectedIP, resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithEmptyXForwardedFor_UsesRemoteIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "203.0.113.5";

            httpContext.Request.Headers["X-Forwarded-For"] = "";
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIP);

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            Assert.Equal(expectedIP, resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithIPv6Address_ReturnsIPv6()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIPv6 = "2001:db8::1";

            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIPv6);

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            Assert.Equal(expectedIPv6, resultIP);
        }

        /// <summary>
        /// A request whose peer is the IPv4 loopback address is reported as the unknown address. Previously only IPv6
        /// loopback was recognised, so local traffic, health checks, sidecars, internal probes, looked like a real
        /// client and could be counted toward a ban, which would cut the site off from its own monitoring.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithLocalhostIPv4_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            // Loopback is not a public client, so the unknown address is returned.
            Assert.Equal("198.51.100.255", resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithLocalhost_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("::1");
            
            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);
            
            // Assert
            Assert.Equal("198.51.100.255", resultIP);
        }

        /// <summary>
        /// In a forwarded chain where the peer and each later hop are trusted proxies, the left-most address is the
        /// original client and is the value returned. That is only safe because trust was verified hop by hop: when
        /// a hop is not trusted the chain stops there, so an attacker cannot prepend an address of their choosing and
        /// have it accepted as their own identity.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithMultipleXForwardedFor_ReturnsFirst()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string firstIP = "203.0.113.10";

            // The peer and the two later hops are the trusted proxies, so the first (client) hop is the answer.
            TrustedProxySetting.Configure(new string[] { "198.51.100.0/24", "203.0.113.11/32", "203.0.113.12/32" });
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.200");
            httpContext.Request.Headers["X-Forwarded-For"] = new StringValues(new[] { firstIP, "203.0.113.11", "203.0.113.12" });

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            Assert.Equal(firstIP, resultIP);
        }

        // EDGE CASE TESTS

        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithNullRemoteIpAddress_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = null;

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            Assert.Equal("198.51.100.255", resultIP);
        }

        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithoutXForwardedFor_UsesRemoteIpAddress()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "198.51.100.1";
            
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(expectedIP);
            
            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);
            
            // Assert
            Assert.Equal(expectedIP, resultIP);
        }

        /// <summary>
        /// A forwarded-for header containing only spaces, with no peer address available either, yields the unknown
        /// address placeholder instead of the spaces. Text that is not an address must never be handed back as one,
        /// because a downstream decision, a ban, a rate limit, a country check, taken on that nonsense would either
        /// crash or silently apply to one shared bucket, letting attackers hide behind the same fake value.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithWhitespaceXForwardedFor_ReturnsDefaultIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();

            httpContext.Request.Headers["X-Forwarded-For"] = "   ";

            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);

            // Assert
            Assert.Equal("198.51.100.255", resultIP);
        }
        /// <summary>
        /// A request arriving from an address inside the configured trusted proxy range is attributed to the client
        /// address named in the forwarded-for header. Behind a load balancer every connection comes from the proxy,
        /// so if the header were ignored the proxy's own address would be recorded for every visitor and one ban would
        /// lock out the entire site while individual attackers went unnoticed.
        /// </summary>
        [Fact]
        public void GetClientPublicIPAddress_FromHttpContext_WithXForwardedFor_ReturnsCorrectIP()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            string expectedIP = "203.0.113.1";

            TrustedProxySetting.Configure(new string[] { "198.51.100.0/24" });
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.200");
            httpContext.Request.Headers["X-Forwarded-For"] = expectedIP;
            
            // Act
            string resultIP = ApiUtility.GetClientPublicIPAddress(httpContext);
            
            // Assert
            Assert.Equal(expectedIP, resultIP);
        }
    }
}
