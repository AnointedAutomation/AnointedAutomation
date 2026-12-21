// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Xunit;
using AnointedAutomation.APIMiddleware;
using Moq;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    public class EndpointAccessMiddlewareTests
    {

        [Fact]
        public void HasBeenHitRecently_ReturnsFalse_ForUnknownPath()
        {
            // Arrange
            string unknownPath = "/api/unknown-" + Guid.NewGuid();
            
            // Act
            bool result = EndpointAccessMiddleware.HasBeenHitRecently(unknownPath);
            
            // Assert
            Assert.False(result, "Unknown path should not be marked as recently accessed");
        }

        [Fact]
        public async Task HasBeenHitRecently_WithEmptyPath_AfterInvoke_ReturnsTrue()
        {
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(_ => Task.CompletedTask);
            await middleware.Invoke(new DefaultHttpContext());
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(string.Empty));
        }

        [Fact]
        public void HasBeenHitRecently_WithNullPath_ThrowsArgumentNullException()
        {
            // Arrange
            string nullPath = NullArgument.Of<string>();

            // Act & Assert - ConcurrentDictionary.TryGetValue throws ArgumentNullException for null keys
            Assert.Throws<System.ArgumentNullException>(() => EndpointAccessMiddleware.HasBeenHitRecently(nullPath));
        }

        [Fact]
        public async Task Invoke_CallsNextMiddleware()
        {
            // Arrange
            var nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new EndpointAccessMiddleware(next);
            var context = new DefaultHttpContext();
            
            // Act
            await middleware.Invoke(context);
            
            // Assert
            Assert.True(nextCalled, "Next middleware should be called");
        }

        [Fact]
        public async Task Invoke_MultipleRequests_TracksAllPaths()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            System.Collections.Generic.List<string> paths = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 100; i++)
            {
                paths.Add("/api/bulk-test-" + Guid.NewGuid() + "/" + i);
            }

            // Act
            foreach (string path in paths)
            {
                DefaultHttpContext context = new DefaultHttpContext();
                context.Request.Path = path;
                await middleware.Invoke(context);
            }

            // Assert - All paths should be tracked
            foreach (string path in paths)
            {
                Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(path), $"Path {path} should be tracked");
            }
        }

        [Fact]
        public async Task Invoke_SamePathTwice_UpdatesLastAccessTime()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            var middleware = new EndpointAccessMiddleware(next);
            
            var path = "/api/test-" + Guid.NewGuid();
            var context = new DefaultHttpContext();
            context.Request.Path = path;
            
            // Act - First request
            await middleware.Invoke(context);
            bool firstResult = EndpointAccessMiddleware.HasBeenHitRecently(path);
            
            // Wait a tiny bit to ensure time difference
            await Task.Delay(10);
            
            // Act - Second request
            await middleware.Invoke(context);
            
            // Assert
            Assert.True(firstResult, "Path should be marked as recently accessed after first hit");
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(path), "Path should be marked as recently accessed after second hit");
        }

        [Fact]
        public async Task Invoke_UpdatesLastAccessedTime()
        {
            // Arrange
            bool nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new EndpointAccessMiddleware(next);
            
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/test";

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(nextCalled, "Next delegate should be called");
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently("/api/test"), "The endpoint should be marked as recently accessed");
        }

        [Fact]
        public async Task Invoke_WhenNextThrows_PathIsStillTracked()
        {
            // Arrange
            string exceptionPath = "/api/exception-test-" + Guid.NewGuid();
            RequestDelegate next = (context) => throw new InvalidOperationException("Test exception");
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = exceptionPath;

            // Act - The middleware must let the failure through; the assertion proves which exception arrived.
            InvalidOperationException expected = await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.Invoke(context));
            Assert.Equal("Test exception", expected.Message);

            // Assert - Path should still be tracked before the exception
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(exceptionPath), "Path should be tracked even when next throws");
        }

        [Fact]
        public async Task Invoke_WhenNextThrows_PropagatesException()
        {
            // Arrange
            RequestDelegate next = (context) => throw new InvalidOperationException("Test exception");
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = "/api/exception-test";

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.Invoke(context));
        }

        [Fact]
        public async Task Invoke_WithEmptyPath_StillTracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = "";

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(""), "Empty path should be tracked");
        }

        [Fact]
        public async Task Invoke_WithNumbersInPath_TracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            // Paths with numbers are common for IDs
            string numberPath = "/api/test-" + Guid.NewGuid() + "/user/12345/details";
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = numberPath;

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(numberPath), "Path with numbers should be tracked");
        }

        [Fact]
        public async Task Invoke_WithQueryString_TracksPathWithoutQueryString()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            string uniquePath = "/api/query-test-" + Guid.NewGuid();
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = uniquePath;
            context.Request.QueryString = new QueryString("?param1=value1&param2=value2");

            // Act
            await middleware.Invoke(context);

            // Assert - Only path should be tracked, not query string
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(uniquePath), "Path should be tracked without query string");
        }

        [Fact]
        public async Task Invoke_WithRootPath_TracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = "/";

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently("/"), "Root path should be tracked");
        }

        [Fact]
        public async Task Invoke_WithSimplePath_TracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            string simplePath = "/api/test-" + Guid.NewGuid() + "/simple";
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = simplePath;

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(simplePath), "Simple path should be tracked");
        }

        [Fact]
        public async Task Invoke_WithSpecialCharactersInPath_TracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            // Use only URL-safe special characters that PathString will accept
            string specialPath = "/api/test-" + Guid.NewGuid() + "/test-path_with.special";
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = specialPath;

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(specialPath), "Path with special characters should be tracked");
        }

        [Fact]
        public async Task Invoke_WithVeryLongPath_TracksPath()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            string longPath = "/api/" + new string('a', 1000);
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Path = longPath;

            // Act
            await middleware.Invoke(context);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(longPath), "Very long path should be tracked");
        }

        [Fact]
        public async Task MultiplePaths_TrackedIndependently()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;
            EndpointAccessMiddleware middleware = new EndpointAccessMiddleware(next);

            string path1 = "/api/test1-" + Guid.NewGuid();
            string path2 = "/api/test2-" + Guid.NewGuid();

            DefaultHttpContext context1 = new DefaultHttpContext();
            context1.Request.Path = path1;

            DefaultHttpContext context2 = new DefaultHttpContext();
            context2.Request.Path = path2;

            // Act
            await middleware.Invoke(context1);
            await middleware.Invoke(context2);

            // Assert
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(path1), "Path1 should be marked as recently accessed");
            Assert.True(EndpointAccessMiddleware.HasBeenHitRecently(path2), "Path2 should be marked as recently accessed");
        }
    }
}
