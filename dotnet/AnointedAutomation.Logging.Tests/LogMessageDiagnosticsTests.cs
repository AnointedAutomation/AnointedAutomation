// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// Covers the 2026-10-28 diagnostics changes: UTC timestamps, caller file:line, exception overloads and
    /// isolated LogAdded subscribers.
    /// </summary>
    public class LogMessageDiagnosticsTests
    {

        [Fact]
        public void Constructor_FromLambda_NamesTheEnclosingMethod()
        {
            Func<LogMessage> make = () => new LogMessage(MessageType.Warning, "lambda caller");

            LogMessage log = make();

            Assert.NotNull(log.LocalOperationName);
            Assert.DoesNotContain("Unknown", log.LocalOperationName);
            Assert.Contains(nameof(LogMessageDiagnosticsTests), log.LocalOperationName);
        }

        [Fact]
        public void DefaultConstructor_DoesNotRaiseLogAdded()
        {
            bool raised = false;
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (string.Equals(e.Log.Message, "initializer-only", StringComparison.Ordinal))
                {
                    raised = true;
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                LogMessage log = new LogMessage { Message = "initializer-only" };

                Assert.False(raised);
                Assert.Equal("initializer-only", log.Message);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        [Fact]
        public void DescribeDeclaringType_NoDeclaringType_UsesModuleName()
        {
            System.Reflection.Emit.DynamicMethod dynamicMethod = new System.Reflection.Emit.DynamicMethod("DynamicProbe", typeof(void), Type.EmptyTypes);
            dynamicMethod.GetILGenerator().Emit(System.Reflection.Emit.OpCodes.Ret);

            string described = LogMessage.DescribeDeclaringType(dynamicMethod);

            Assert.False(string.IsNullOrEmpty(described));
            Assert.NotEqual("Unknown", described);
        }

        [Fact]
        public void DescribeDeclaringType_UsesDeclaringTypeFullName()
        {
            System.Reflection.MethodBase? method = typeof(LogMessageDiagnosticsTests).GetMethod(nameof(DescribeDeclaringType_UsesDeclaringTypeFullName));

            Assert.NotNull(method);
            Assert.Equal(typeof(LogMessageDiagnosticsTests).FullName, LogMessage.DescribeDeclaringType(method));
        }

        [Fact]
        public void ExceptionOverload_KeepsTypeMessageAndStack()
        {
            Action fail = () =>
            {
                throw new InvalidOperationException("outer", new ArgumentException("inner detail"));
            };
            InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(fail);

            LogMessage log = LogMessage.Error("Order 42 capture failed", thrown);

            Assert.StartsWith("Order 42 capture failed", log.Message);
            Assert.Contains("System.InvalidOperationException: outer", log.Message);
            Assert.Contains("inner detail", log.Message);
            Assert.Contains(nameof(ExceptionOverload_KeepsTypeMessageAndStack), log.Message);
            Assert.Equal(typeof(InvalidOperationException).FullName, log.ExceptionType);
            Assert.Equal(MessageType.Error, log.messageType);
        }

        [Fact]
        public void ExceptionOverload_NullException_LogsMessageOnly()
        {
            LogMessage log = LogMessage.Critical("no exception", (Exception?)null);

            Assert.Equal("no exception", log.Message);
            Assert.Null(log.ExceptionType);
        }

        [Fact]
        public void Factory_RecordsCallerFileMemberAndLine()
        {
            LogMessage log = LogMessage.Error("caller check");

            Assert.Equal(nameof(Factory_RecordsCallerFileMemberAndLine), log.CallerMemberName);
            Assert.EndsWith("LogMessageDiagnosticsTests.cs", log.CallerFilePath);
            Assert.True(log.callerLineNumber > 0);
            Assert.Equal($"LogMessageDiagnosticsTests.{nameof(Factory_RecordsCallerFileMemberAndLine)}:{log.callerLineNumber}", log.LocalOperationName);
        }
        [Fact]
        public void Factory_StampsUtcTimestamp()
        {
            LogMessage log = LogMessage.Warning("utc check");

            Assert.Equal(DateTimeKind.Utc, log.timeStamp.Kind);
        }

        [Fact]
        public void FormatOperationName_HandlesWindowsPathsAndMissingInfo()
        {
            Assert.Equal("Foo.Bar:12", LogMessage.FormatOperationName("Bar", @"C:\src\App\Foo.cs", 12));
            Assert.Equal("Foo.Bar", LogMessage.FormatOperationName("Bar", "/src/App/Foo.cs", 0));
            Assert.Null(LogMessage.FormatOperationName("", "/src/App/Foo.cs", 3));
            Assert.Null(LogMessage.FormatOperationName("Bar", "", 3));
        }

        [Fact]
        public void LongId_IsKept()
        {
            long id = 5_000_000_000L;

            LogMessage log = LogMessage.Warning(id, "big id");

            Assert.Equal(id, log.id);
        }

        /// <summary>
        /// Proves a structured-property factory called from an async method records the source method, not MoveNext.
        /// </summary>
        [Fact]
        public async Task PropertyFactory_InAsyncMethod_RecordsSourceCaller()
        {
            await Task.Yield();

            LogMessage log = LogMessage.Warning("async properties", ("orderId", 8));

            Assert.Equal(nameof(PropertyFactory_InAsyncMethod_RecordsSourceCaller), log.CallerMemberName);
            Assert.EndsWith("LogMessageDiagnosticsTests.cs", log.CallerFilePath);
            Assert.True(log.callerLineNumber > 0);
            Assert.DoesNotContain("MoveNext", log.LocalOperationName);
            Assert.StartsWith($"LogMessageDiagnosticsTests.{nameof(PropertyFactory_InAsyncMethod_RecordsSourceCaller)}:", log.LocalOperationName);
        }

        /// <summary>
        /// Proves the params property packer keeps every supplied property in order and skips an empty key.
        /// </summary>
        [Fact]
        public void PropertyFactory_PacksAllPropertiesAndSkipsEmptyKeys()
        {
            LogMessage log = LogMessage.Warning("many properties", ("a", 1), ("", 2), ("b", 3), ("c", 4));

            Assert.NotNull(log.StructuredProperties);
            Assert.Equal(3, log.StructuredProperties.Count);
            Assert.Equal(1, log.StructuredProperties["a"]);
            Assert.Equal(3, log.StructuredProperties["b"]);
            Assert.Equal(4, log.StructuredProperties["c"]);
        }

        /// <summary>
        /// Proves a structured-property factory captures the same caller file, member and line as the plain overload.
        /// </summary>
        [Fact]
        public void PropertyFactory_RecordsCallerFileMemberAndLine()
        {
            LogMessage log = LogMessage.Warning("caller properties", ("orderId", 7));

            Assert.Equal(nameof(PropertyFactory_RecordsCallerFileMemberAndLine), log.CallerMemberName);
            Assert.EndsWith("LogMessageDiagnosticsTests.cs", log.CallerFilePath);
            Assert.True(log.callerLineNumber > 0);
            Assert.Equal($"LogMessageDiagnosticsTests.{nameof(PropertyFactory_RecordsCallerFileMemberAndLine)}:{log.callerLineNumber}", log.LocalOperationName);
        }

        /// <summary>
        /// Proves SafeText still catches recoverable formatting failures without throwing.
        /// </summary>
        [Fact]
        public void SafeText_FormattingFailure_ReturnsFallbackText()
        {
            string? text = LogMessage.SafeText(new ThrowingFormatToString());

            Assert.Equal("<AnointedAutomation.Logging.Tests.LogMessageDiagnosticsTests+ThrowingFormatToString ToString threw InvalidOperationException>", text);
        }

        /// <summary>
        /// Proves SafeText lets an OutOfMemoryException propagate instead of hiding it as property text.
        /// </summary>
        [Fact]
        public void SafeText_OutOfMemoryException_Propagates()
        {
            Assert.Throws<OutOfMemoryException>(() => LogMessage.SafeText(new OutOfMemoryToString()));
        }

        [Fact]
        public void ThrowingSubscriber_DoesNotReachCallerOrOtherSubscribers()
        {
            string marker = "isolation-" + Guid.NewGuid().ToString("N");
            bool secondCalled = false;
            LogMessage.LogAddedEventHandler throwing = (sender, e) =>
            {
                if (string.Equals(e.Log.Message, marker, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("subscriber failure");
                }
            };
            LogMessage.LogAddedEventHandler second = (sender, e) =>
            {
                if (string.Equals(e.Log.Message, marker, StringComparison.Ordinal))
                {
                    secondCalled = true;
                }
            };
            LogMessage.LogAdded += throwing;
            LogMessage.LogAdded += second;
            try
            {
                LogMessage log = LogMessage.Error(marker);

                Assert.NotNull(log);
                Assert.True(secondCalled, "a later subscriber must still run after an earlier one throws");
            }
            finally
            {
                LogMessage.LogAdded -= throwing;
                LogMessage.LogAdded -= second;
            }
        }

        private sealed class OutOfMemoryToString
        {
            public override string ToString() => Fail();

            private static string Fail()
            {
                throw new OutOfMemoryException("simulated out of memory");
            }
        }

        private sealed class ThrowingFormatToString
        {
            public override string ToString() => Fail();

            private static string Fail()
            {
                throw new InvalidOperationException("format failed");
            }
        }
    }
}
