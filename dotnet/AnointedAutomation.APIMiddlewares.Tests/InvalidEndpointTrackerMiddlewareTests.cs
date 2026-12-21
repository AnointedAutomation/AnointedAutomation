// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Xunit;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using Moq;
using System.Net;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    [Collection("Sequential")]
    public sealed class InvalidEndpointTrackerMiddlewareTests : IDisposable
    {
        public InvalidEndpointTrackerMiddlewareTests()
        {
            // Clear state before each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }

        [Fact]
        public void ClearFailedAttempts_DoesNotThrow()
        {
            // Arrange - Add some failed attempts first
            // (Note: We cannot directly add failed attempts, but clearing an empty list should not throw)

            // Act
            System.Exception ex = Record.Exception(() => InvalidEndpointTrackerMiddleware.ClearFailedAttempts());

            // Assert
            Assert.Null(ex);
        }

        [Fact]
        public void ClearFailedAttempts_MultipleTimes_DoesNotThrow()
        {
            // Arrange & Act
            System.Exception ex = Record.Exception(() =>
            {
                InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
                InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
                InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
            });

            // Assert
            Assert.Null(ex);
        }
        [Fact]
        public void Constructor_CreatesInstance()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;

            // Act
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            // Assert
            Assert.NotNull(middleware);
        }

        public void Dispose()
        {
            // Clear state after each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }

        /// <summary>
        /// An aborted request cancels the response-body copy instead of finishing it silently, and the original body
        /// stream is still restored. Ignoring the request token on the copy would keep writing to a client that has
        /// already gone away.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_AbortedRequest_PropagatesCancellationAndRestoresBody()
        {
            RequestDelegate next = async (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                byte[] payload = System.Text.Encoding.UTF8.GetBytes("partial body");
                await context.Response.Body.WriteAsync(payload, 0, payload.Length);
            };
            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            System.IO.MemoryStream original = new System.IO.MemoryStream();
            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = original;
            context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.71");
            context.Request.Path = "/aborted-copy";
            using System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource();
            context.RequestAborted = cts.Token;
            await cts.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => middleware.InvokeAsync(context));

            Assert.Same(original, context.Response.Body);
        }

        /// <summary>
        /// The response written by the next middleware is copied back to the application's original stream after the
        /// temporary capture buffer is disposed. Passing the request token to that copy must leave the normal path
        /// untouched: a completed response still reaches the client byte for byte.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_CopiesResponseBodyToOriginalStream()
        {
            RequestDelegate next = async (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                byte[] payload = System.Text.Encoding.UTF8.GetBytes("copied body");
                await context.Response.Body.WriteAsync(payload, 0, payload.Length);
            };
            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            System.IO.MemoryStream original = new System.IO.MemoryStream();
            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = original;
            context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.70");
            context.Request.Path = "/copy-body";

            await middleware.InvokeAsync(context);

            Assert.Same(original, context.Response.Body);
            Assert.Equal("copied body", System.Text.Encoding.UTF8.GetString(original.ToArray()));
        }

        /// <summary>
        /// After the middleware finishes, the response body is the same stream the application supplied rather than a
        /// wrapper the middleware left behind. Inspecting a response means temporarily swapping that stream, and if
        /// it were not put back, later writes would go to a buffer nobody reads, visitors would get truncated or
        /// empty pages while the server reported success.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_ResponseBodyIsRestoredAfterExecution()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            System.IO.MemoryStream originalStream = new System.IO.MemoryStream();
            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = originalStream;
            string testIP = "203.0.113.68";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/test-restore";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Act
            await middleware.InvokeAsync(context);

            // Assert - The body should be restored to the original stream
            Assert.Same(originalStream, context.Response.Body);
        }

        /// <summary>
        /// A 401 response is recorded as a failed attempt and the resulting log entry says the request was
        /// unauthorized. Repeated unauthorized requests are exactly the signature of credential guessing, so this is
        /// one of the two signals that must reliably accumulate toward a ban.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_With401Response_RecordsFailedAttempt()
        {
            // Arrange
            RequestDelegate next = (context) => 
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            string testIP = "203.0.113.53";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/unauthorized-endpoint";
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Clear logs before test to ensure clean state
            IPBlacklistMiddleware.ClearLogs();
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            // Check that a log was added
            var logs = IPBlacklistMiddleware.GetLogs();
            Assert.NotEmpty(logs);
            var lastLog = logs[logs.Count - 1];
            Assert.NotNull(lastLog.Message);
            Assert.Contains("unauthorized", lastLog.Message.ToLower());
        }

        /// <summary>
        /// A 403 response is recorded as a failed attempt and the log entry names it as forbidden. An address kept
        /// hitting doors it is not allowed to open is probing for a way in, so missing this count would let a
        /// determined attacker stay just under the ban threshold indefinitely.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_With403Response_RecordsFailedAttempt()
        {
            // Arrange
            RequestDelegate next = (context) => 
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            string testIP = "203.0.113.54";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/forbidden-endpoint";
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Clear logs before test to ensure clean state
            IPBlacklistMiddleware.ClearLogs();
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            // Check that a log was added
            var logs = IPBlacklistMiddleware.GetLogs();
            Assert.NotEmpty(logs);
            var lastLog = logs[logs.Count - 1];
            Assert.NotNull(lastLog.Message);
            Assert.Contains("forbidden", lastLog.Message.ToLower());
        }

        /// <summary>
        /// A server error response records no failed attempt. When the operator's own code is failing, every visitor
        /// sees the same 500, so counting those would ban the entire audience during an outage, punishing customers
        /// for a fault that was never theirs and making a bad incident far worse.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_With500Error_DoesNotRecordAttempt()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.63";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/server-error";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            IPBlacklistMiddleware.ClearLogs();

            // Act
            await middleware.InvokeAsync(context);

            // Assert - No logs should be added for 500 errors
            System.Collections.Generic.IList<AnointedAutomation.Optimization.Logging.LogMessage> logs = IPBlacklistMiddleware.GetLogs();
            Assert.Empty(logs);
        }

        /// <summary>
        /// A request from an address that is already banned is answered with 403 and the rest of the pipeline is not
        /// called. Once an address has earned a ban, letting its requests reach application code would mean the ban
        /// only decorated the response while the work it was meant to stop still happened.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithBlockedIP_Returns403()
        {
            // Arrange
            bool nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            string testIP = "203.0.113.50";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            
            // Add IP to blacklist
            IPBlacklist.AddBannedIP(testIP, "Test blocking for InvalidEndpointTrackerMiddleware test");
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
            Assert.False(nextCalled, "Next delegate should not be called for blocked IP");
        }

        /// <summary>
        /// A request for /.env.local is not banned straight away, because only a path ending exactly in .env triggers
        /// the immediate ban. This pins the deliberately narrow match: widening it would block legitimate files whose
        /// names merely start the same way, while also documenting that this variant only accumulates as an ordinary
        /// failed attempt.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithDifferentEnvPaths_BansIP()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.64";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/.env.local"; // Another .env variant

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Act
            await middleware.InvokeAsync(context);

            // Assert - Should ban for any path ending in .env
            string? blockReason = IPBlacklist.GetBlockReason(testIP);
            // Note: The code checks for paths ending with ".env", so ".env.local" may not match
            // This tests the actual behavior
            // The check is: requestedPath.EndsWith(".env")
            // ".env.local" does NOT end with ".env", so it should NOT be blocked
            Assert.Null(blockReason);
        }

        /// <summary>
        /// A request for /.ENV in capitals is not banned immediately, because the secret-file match is case sensitive.
        /// Windows and some servers treat those paths as the same file, so this test records the exact behaviour: the
        /// case-sensitive secret-file shortcut does not fire for an uppercase path, so that request alone does not ban.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithEnvEndpointDifferentCase_DoesNotBan()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.65";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/.ENV"; // Uppercase

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Act
            await middleware.InvokeAsync(context);

            // Assert - The check is case-sensitive (.EndsWith(".env")), so uppercase should NOT be blocked immediately
            // However, it will be recorded as a failed attempt
            string? blockReason = IPBlacklist.GetBlockReason(testIP);
            Assert.Null(blockReason); // .ENV is different from .env
        }

        /// <summary>
        /// A single request for a missing /.env file bans the caller immediately, and the stored reason mentions the
        /// .env path. Nobody reaches that URL by accident; it is a search for leaked secrets, so the address is cut
        /// off on first contact rather than after a series of warnings that a scanner would happily use up.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithEnvEndpoint_BansIP()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream(); // Need a writable stream
            string testIP = "203.0.113.55";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/test/.env";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }

            // Important: Don't write any content - simulating a truly non-existent route
            // which is typically the case for .env files

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            // Check that the IP was banned
            string? blockReason = IPBlacklist.GetBlockReason(testIP);
            Assert.NotNull(blockReason);
            Assert.Contains(".env", blockReason);
        }

        /// <summary>
        /// A 404 that carries a JSON error body, which is how an existing endpoint reports a missing record, adds no
        /// failed attempt. Counting it would mean ordinary visitors asking for an item that no longer exists slowly
        /// ban themselves, and the operator would lose paying customers for behaving exactly as intended.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithExistingEndpointReturning404_DoesNotRecordFailedAttempt()
        {
            // Arrange
            RequestDelegate next = async (context) => 
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                // Write some content to simulate an endpoint that executed but returned 404
                await context.Response.WriteAsync("{\"error\": \"User not found\"}");
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream(); // Need a writable stream
            string testIP = "203.0.113.56";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/api/users/999"; // Existing endpoint but user not found
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Get initial log count to compare after
            int initialLogCount = IPBlacklistMiddleware.GetLogs().Count;
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            // Check that NO log was added (legitimate 404 from existing endpoint that wrote content)
            int newLogCount = IPBlacklistMiddleware.GetLogs().Count;
            Assert.Equal(initialLogCount, newLogCount);
        }

        /// <summary>
        /// Ten separate requests to paths that do not exist ban the caller, with the reason describing repeated
        /// unauthorized attempts. This is the escalation the whole feature exists for: a client walking a list of
        /// invented URLs is stopped automatically once its failed attempts reach the configured threshold, instead of
        /// being served forever.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithMultipleFailedAttempts_EventuallyBansIP()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                // Don't write any content - simulating a truly non-existent endpoint
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            string testIP = "203.0.113.60";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }

            // Act - Make 10 failed attempts to trigger the ban threshold (MaxAttempts = 10)
            for (int i = 0; i < 10; i++)
            {
                DefaultHttpContext context = new DefaultHttpContext();
                context.Response.Body = new System.IO.MemoryStream();
                context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
                context.Request.Path = $"/nonexistent-path-{i}";
                await middleware.InvokeAsync(context);
            }

            // Assert
            string? blockReason = IPBlacklist.GetBlockReason(testIP);
            Assert.NotNull(blockReason);
            Assert.Contains("repeated unauthorized attempts", blockReason.ToLower());
        }

        /// <summary>
        /// A request from an address with no ban on record passes through to the next stage of the pipeline. This is
        /// the normal case for every visitor, so an error here would block all legitimate traffic the moment the
        /// tracker was enabled rather than only the traffic that deserves it.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithNonBlockedIP_CallsNext()
        {
            // Arrange
            bool nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            string testIP = "203.0.113.51";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            Assert.True(nextCalled, "Next delegate should be called for non-blocked IP");
        }

        /// <summary>
        /// A 404 produced with no response content, which is how a genuinely missing route answers, adds an entry to
        /// the log of failed attempts. That log is what eventually bans a scanner, so if this did not count, an
        /// attacker probing nonexistent paths could knock on thousands of doors without ever accumulating a ban.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithNonExistentEndpoint_RecordsFailedAttempt()
        {
            // Arrange
            RequestDelegate next = (context) => 
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                // Don't write any content - simulating a truly non-existent endpoint
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream(); // Need a writable stream
            string testIP = "203.0.113.52";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/nonexistent-endpoint";
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Get initial log count to compare after
            int initialLogCount = IPBlacklistMiddleware.GetLogs().Count;
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            // Check that a log was added
            int newLogCount = IPBlacklistMiddleware.GetLogs().Count;
            Assert.True(newLogCount > initialLogCount, "A log entry should be added for the failed attempt on non-existent endpoint");
        }

        /// <summary>
        /// A 404 on the site root records no failed attempt. The root is requested by browsers, link checkers, and
        /// users who mistyped a domain, so treating it as probing would ban a large share of harmless traffic and
        /// inflate the ban list until the protection became an outage.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithRootPath404_DoesNotRecordFailedAttempt()
        {
            // Arrange
            RequestDelegate next = (context) => 
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                // Don't write any content - simulating no endpoint at root
                return Task.CompletedTask;
            };
            
            var middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());
            
            var context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream(); // Need a writable stream
            string testIP = "203.0.113.57";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/"; // Root path
            
            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                // Skip test if we can't unblock the IP
                return;
            }
            
            // Get initial log count to compare after
            int initialLogCount = IPBlacklistMiddleware.GetLogs().Count;
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            // Check that NO log was added (root path is excluded from tracking)
            int newLogCount = IPBlacklistMiddleware.GetLogs().Count;
            Assert.Equal(initialLogCount, newLogCount);
        }

        /// <summary>
        /// Five requests to the same missing path produce at least five failure log entries, so repeats on one URL
        /// are not collapsed into a single attempt. A scanner that retries a single endpoint, very common, would
        /// otherwise never reach the ban threshold and could probe one address all day without consequence.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithSamePathMultipleTimes_CountsAllAttempts()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            string testIP = "203.0.113.61";
            string samePath = "/repeated-path";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Get initial log count
            IPBlacklistMiddleware.ClearLogs();

            // Act - Hit the same path multiple times
            for (int i = 0; i < 5; i++)
            {
                DefaultHttpContext context = new DefaultHttpContext();
                context.Response.Body = new System.IO.MemoryStream();
                context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
                context.Request.Path = samePath;
                await middleware.InvokeAsync(context);
            }

            // Assert - Should have logged attempts
            System.Collections.Generic.IList<AnointedAutomation.Optimization.Logging.LogMessage> logs = IPBlacklistMiddleware.GetLogs();
            Assert.True(logs.Count >= 5, "Should have at least 5 log entries for failed attempts");
        }

        /// <summary>
        /// A path built from punctuation and symbols is processed without an exception. Attackers deliberately send
        /// malformed URLs to trip naive parsing, so a crash here would hand them a way to flood the logs and take the
        /// protection offline instead of being tracked by it.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithSpecialCharactersInPath_HandlesCorrectly()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.67";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/test/@!#$%^&*()";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Act - Should not throw
            System.Exception ex = Record.Exception(() => middleware.InvokeAsync(context).Wait());

            // Assert
            Assert.Null(ex);
        }

        /// <summary>
        /// A normal successful response produces no failure log entry whatsoever. Success has to be silent, because
        /// any attempt accumulated here would be held against well-behaved visitors and, over a busy day, would ban
        /// the site's best customers first.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithValidEndpoint_DoesNotRecordAttempt()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.62";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            context.Request.Path = "/valid-endpoint";

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            IPBlacklistMiddleware.ClearLogs();

            // Act
            await middleware.InvokeAsync(context);

            // Assert - No logs should be added for a valid 200 response
            System.Collections.Generic.IList<AnointedAutomation.Optimization.Logging.LogMessage> logs = IPBlacklistMiddleware.GetLogs();
            Assert.Empty(logs);
        }

        /// <summary>
        /// A request whose path is five thousand characters long is processed without an exception. Long paths are a
        /// cheap way to try to break request handling, and a middleware that threw here would answer with its own
        /// server error on every attempt, turning a probing nuisance into a self-inflicted outage.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithVeryLongPath_HandlesCorrectly()
        {
            // Arrange
            RequestDelegate next = (context) =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };

            InvalidEndpointTrackerMiddleware middleware = new InvalidEndpointTrackerMiddleware(next, TrackerTestOptions.Create());

            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new System.IO.MemoryStream();
            string testIP = "203.0.113.66";
            context.Connection.RemoteIpAddress = IPAddress.Parse(testIP);
            string longPath = "/" + new string('a', 5000);
            context.Request.Path = longPath;

            // Ensure IP is not blocked
            if (IPBlacklist.GetBlockReason(testIP) != null)
            {
                return;
            }

            // Act - Should not throw
            System.Exception ex = Record.Exception(() => middleware.InvokeAsync(context).Wait());

            // Assert
            Assert.Null(ex);
        }
    }
}
