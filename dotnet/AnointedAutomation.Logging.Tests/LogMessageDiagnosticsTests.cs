// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// Covers the 2026-10-28 diagnostics changes: UTC timestamps, caller file:line, exception overloads and
    /// isolated LogAdded subscribers.
    /// </summary>
    public class LogMessageDiagnosticsTests
    {

        private const string AaDuplicateLiteral1 = "initializer-only";
        private const string AaDuplicateLiteral2 = "Owner.dll";
        private const string AaDuplicateLiteral3 = "LogMessageDiagnosticsTests.cs";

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
                if (string.Equals(e.Log.Message, AaDuplicateLiteral1, StringComparison.Ordinal))
                {
                    raised = true;
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                LogMessage log = new LogMessage { Message = AaDuplicateLiteral1 };

                Assert.False(raised);
                Assert.Equal(AaDuplicateLiteral1, log.Message);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        /// <summary>
        /// Proves a method without a declaring type is named by the assembly or module that owns it.
        /// </summary>
        [Fact]
        public void DescribeDeclaringType_NoDeclaringType_UsesOwnerName()
        {
            Assert.Equal(AaDuplicateLiteral2, LogMessage.DescribeDeclaringType(null, AaDuplicateLiteral2));
        }

        /// <summary>
        /// Proves the declaring type wins over the owner's name.
        /// </summary>
        [Fact]
        public void DescribeDeclaringType_UsesDeclaringTypeName()
        {
            Assert.Equal("App.Orders", LogMessage.DescribeDeclaringType("App.Orders", AaDuplicateLiteral2));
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
            Assert.EndsWith(AaDuplicateLiteral3, log.CallerFilePath);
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

        /// <summary>
        /// Proves only a type called exactly LogMessage is skipped in the stack walk, wherever it is declared.
        /// </summary>
        [Theory]
        [InlineData("AnointedAutomation.Logging.LogMessage", true)]
        [InlineData("LogMessage", true)]
        [InlineData("App.Outer+LogMessage", true)]
        [InlineData("AnointedAutomation.Logging.LogMessageLogger", false)]
        [InlineData("App.MyLogMessage", false)]
        [InlineData("AnointedAutomation.Logging.LogMessage+Nested", false)]
        [InlineData("App.LogMessage.Orders", false)]
        public void IsLogMessageType_MatchesTheSimpleNameOnly(string typeName, bool expected)
        {
            Assert.Equal(expected, LogMessage.IsLogMessageType(typeName));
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
            Assert.EndsWith(AaDuplicateLiteral3, log.CallerFilePath);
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
            Assert.EndsWith(AaDuplicateLiteral3, log.CallerFilePath);
            Assert.True(log.callerLineNumber > 0);
            Assert.Equal($"LogMessageDiagnosticsTests.{nameof(PropertyFactory_RecordsCallerFileMemberAndLine)}:{log.callerLineNumber}", log.LocalOperationName);
        }

        /// <summary>
        /// Proves a frame of a dynamic method, which has no declaring type, still names its owner and method.
        /// </summary>
        [Fact]
        public void ReadFrame_DynamicMethod_NamesOwnerAndMethod()
        {
            System.Reflection.Emit.DynamicMethod dynamicMethod = new System.Reflection.Emit.DynamicMethod("DynamicProbe", typeof(System.Diagnostics.StackTrace), Type.EmptyTypes);
            System.Reflection.Emit.ILGenerator generator = dynamicMethod.GetILGenerator();
            System.Reflection.ConstructorInfo? constructor = typeof(System.Diagnostics.StackTrace).GetConstructor(Type.EmptyTypes);
            Assert.NotNull(constructor);
            generator.Emit(System.Reflection.Emit.OpCodes.Newobj, constructor);
            generator.Emit(System.Reflection.Emit.OpCodes.Ret);
            Func<System.Diagnostics.StackTrace> probe = (Func<System.Diagnostics.StackTrace>)dynamicMethod.CreateDelegate(typeof(Func<System.Diagnostics.StackTrace>));

            System.Diagnostics.StackFrame? frame = probe().GetFrame(0);
            Assert.NotNull(frame);
            (string TypeName, string MethodName)? read = LogMessage.ReadFrame(frame);

            Assert.True(read.HasValue);
            Assert.Equal("DynamicProbe", read.Value.MethodName);
            Assert.False(string.IsNullOrEmpty(read.Value.TypeName));
        }

        /// <summary>
        /// Proves the names match what reflection gives for the same frame, nested and generic types included, so
        /// logs keep the operation names they had before.
        /// </summary>
        [Fact]
        public void ReadFrame_MatchesReflectionNames()
        {
            System.Diagnostics.StackFrame[] frames = { new System.Diagnostics.StackFrame(), GenericProbe<string>.Capture("probe").Frame };

            foreach (System.Diagnostics.StackFrame frame in frames)
            {
                System.Reflection.MethodBase? expected = frame.GetMethod();
                Assert.NotNull(expected);
                Assert.NotNull(expected.DeclaringType);
                (string TypeName, string MethodName)? read = LogMessage.ReadFrame(frame);

                Assert.True(read.HasValue);
                Assert.Equal(expected.DeclaringType.FullName, read.Value.TypeName);
                Assert.Equal(expected.Name, read.Value.MethodName);
            }
        }

        /// <summary>
        /// Proves a frame past the end of the stack, which has no method, reads as null instead of throwing.
        /// </summary>
        [Fact]
        public void ReadFrame_NoMethod_ReturnsNull()
        {
            Assert.Null(LogMessage.ReadFrame(new System.Diagnostics.StackFrame(100000)));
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

        private static class GenericProbe<T>
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            public static (T Value, System.Diagnostics.StackFrame Frame) Capture(T value) => (value, new System.Diagnostics.StackFrame());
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
