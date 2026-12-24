// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Tests for DelegatingMongoHelper. The reflection tests walk every IMongoHelper member, so a member added to the
    /// interface must be forwarded by DelegatingMongoHelper in the same change or these tests fail.
    /// </summary>
    public class DelegatingMongoHelperTests
    {
        [Fact]
        public async Task Current_IsResolvedOnEveryCall()
        {
            Mock<IMongoHelper> first = new Mock<IMongoHelper>();
            Mock<IMongoHelper> second = new Mock<IMongoHelper>();
            first.Setup(h => h.CountAsync("c", It.IsAny<FilterDefinition<object>>())).ReturnsAsync(1L);
            second.Setup(h => h.CountAsync("c", It.IsAny<FilterDefinition<object>>())).ReturnsAsync(2L);
            SwitchingHelper helper = new SwitchingHelper(first.Object);

            long a = await helper.CountAsync("c", FilterDefinition<object>.Empty);
            helper.Target = second.Object;
            long b = await helper.CountAsync("c", FilterDefinition<object>.Empty);

            Assert.Equal(1L, a);
            Assert.Equal(2L, b);
        }

        [Fact]
        public void EveryInterfaceMember_IsImplementedByDelegatingMongoHelperAsVirtual()
        {
            InterfaceMapping map = typeof(DelegatingMongoHelper).GetInterfaceMap(typeof(IMongoHelper));
            Assert.Equal(typeof(IMongoHelper).GetMethods().Length, map.TargetMethods.Length);
            foreach (MethodInfo target in map.TargetMethods)
            {
                Assert.Equal(typeof(DelegatingMongoHelper), target.DeclaringType);
                Assert.True(target.IsVirtual && !target.IsFinal, target + " must be overridable");
            }
        }

        [Theory]
        [MemberData(nameof(MemberNames))]
        public void EveryInterfaceMethod_PassesThroughToCurrent(string member)
        {
            MethodInfo method = InterfaceMethods().Single(
                m => string.Equals(m.ToString(), member, StringComparison.Ordinal));
            MethodInfo closed = Close(method);
            IMongoHelper inner = DispatchProxy.Create<IMongoHelper, RecordingProxy>();
            RecordingProxy recorder = (RecordingProxy)(object)inner;
            object? expectedReturn = SampleReturn(closed.ReturnType);
            recorder.ReturnValue = expectedReturn;
            TestHelper helper = new TestHelper(inner);
            using System.Threading.CancellationTokenSource source = new System.Threading.CancellationTokenSource();
            object?[] args = closed.GetParameters().Select((p, i) => SampleArg(p.ParameterType, i, source.Token)).ToArray();

            object? actual = closed.Invoke(helper, args);

            Assert.Equal(1, helper.CurrentCalls);
            Assert.NotNull(recorder.LastMethod);
            Assert.Equal(closed.ToString(), recorder.LastMethod.ToString());
            Assert.Equal(args, recorder.LastArgs);
            Assert.Same(expectedReturn, actual);
        }

        public static IEnumerable<object[]> MemberNames() =>
            InterfaceMethods().Select(m => new object[] { $"{m}" });

        [Fact]
        public async Task NewGatewayMembers_ForwardToCurrent()
        {
            Mock<IMongoHelper> inner = new Mock<IMongoHelper>();
            FilterDefinition<object> filter = FilterDefinition<object>.Empty;
            FieldDefinition<object, string> field = new StringFieldDefinition<object, string>("name");
            object document = new object();
            System.Threading.CancellationToken token = System.Threading.CancellationToken.None;
            inner.Setup(h => h.DropIndexIfExistsAsync("c", "i", token)).ReturnsAsync(true);
            inner.Setup(h => h.CollectionExistsAsync("c", token)).ReturnsAsync(true);
            inner.Setup(h => h.ReplaceDocumentAsync("c", filter, document, true, token)).ReturnsAsync(new Mock<ReplaceOneResult>().Object);
            inner.Setup(h => h.DistinctAsync("c", field, filter, token)).ReturnsAsync(new List<string> { "x" });
            TestHelper helper = new TestHelper(inner.Object);

            bool dropped = await helper.DropIndexIfExistsAsync("c", "i", token);
            bool exists = await helper.CollectionExistsAsync("c", token);
            ReplaceOneResult replaced = await helper.ReplaceDocumentAsync("c", filter, document, true, token);
            List<string> distinct = await helper.DistinctAsync("c", field, filter, token);

            Assert.True(dropped);
            Assert.True(exists);
            Assert.NotNull(replaced);
            Assert.Single(distinct);
            inner.Verify(h => h.DropIndexIfExistsAsync("c", "i", token), Times.Once);
            inner.Verify(h => h.CollectionExistsAsync("c", token), Times.Once);
            inner.Verify(h => h.ReplaceDocumentAsync("c", filter, document, true, token), Times.Once);
            inner.Verify(h => h.DistinctAsync("c", field, filter, token), Times.Once);
            Assert.Equal(4, helper.CurrentCalls);
        }

        [Fact]
        public void PropertyGetters_ReadFromCurrent()
        {
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
            Mock<IMongoHelper> inner = new Mock<IMongoHelper>();
            inner.SetupGet(h => h.Database).Returns(database.Object);
            inner.SetupGet(h => h.DbName).Returns("tenant-db");
            TestHelper helper = new TestHelper(inner.Object);

            Assert.Same(database.Object, helper.Database);
            Assert.Equal("tenant-db", helper.DbName);
            Assert.Equal(2, helper.CurrentCalls);
        }

        [Fact]
        public void Setters_ThrowDefaultMessage_AndNeverTouchCurrent()
        {
            Mock<IMongoHelper> inner = new Mock<IMongoHelper>(MockBehavior.Strict);
            TestHelper helper = new TestHelper(inner.Object);

            InvalidOperationException dbError = Assert.Throws<InvalidOperationException>(() => helper.Database = new Mock<IMongoDatabase>().Object);
            InvalidOperationException nameError = Assert.Throws<InvalidOperationException>(() => helper.DbName = "x");

            Assert.Contains("TestHelper", dbError.Message);
            Assert.Equal(dbError.Message, nameError.Message);
            Assert.Equal(0, helper.CurrentCalls);
        }

        [Fact]
        public void Setters_UseOverriddenMessage()
        {
            CustomMessageHelper helper = new CustomMessageHelper();

            Assert.Equal("custom never-set message", Assert.Throws<InvalidOperationException>(() => helper.Database = NullArgument.Of<IMongoDatabase>()).Message);
            Assert.Equal("custom never-set message", Assert.Throws<InvalidOperationException>(() => helper.DbName = null).Message);
        }

        private static MethodInfo Close(MethodInfo method) =>
            method.IsGenericMethodDefinition
                ? method.MakeGenericMethod(method.GetGenericArguments().Select(_ => typeof(object)).ToArray())
                : method;

        private static IEnumerable<MethodInfo> InterfaceMethods() =>
            typeof(IMongoHelper).GetMethods().Where(m => !m.IsSpecialName);

        private static object? SampleArg(Type type, int index, System.Threading.CancellationToken token)
        {
            if (type == typeof(string)) return "arg" + index;
            if (type == typeof(int)) return 100 + index;
            if (type == typeof(bool)) return index % 2 == 0;
            if (type == typeof(System.Threading.CancellationToken)) return token;
            if (type.IsValueType) return Activator.CreateInstance(type);
            return null;
        }

        private static object? SampleReturn(Type type)
        {
            if (type == typeof(void)) return null;
            if (type == typeof(Task)) return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            {
                Type result = type.GetGenericArguments()[0];
                object? value = result.IsValueType ? Activator.CreateInstance(result) : null;
                MethodInfo fromResult = typeof(Task).GetMethod(nameof(Task.FromResult)) ?? throw new InvalidOperationException("Task.FromResult was not found.");
                return fromResult.MakeGenericMethod(result).Invoke(null, new[] { value });
            }
            if (type == typeof(List<string>)) return new List<string> { "marker" };
            return null;
        }

        private sealed class CustomMessageHelper : DelegatingMongoHelper
        {
            protected override string NeverSetMessage => "custom never-set message";
            protected override IMongoHelper Current() => throw new InvalidOperationException("Current must not be called by a setter");
        }

        /// <summary>Records the last call made to it and returns a marker value of the method's return type.</summary>
        public class RecordingProxy : DispatchProxy
        {
            public object?[]? LastArgs { get; private set; }
            public MethodInfo? LastMethod { get; private set; }
            public object? ReturnValue { get; set; }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                LastMethod = targetMethod;
                LastArgs = args;
                return ReturnValue;
            }
        }

        private sealed class SwitchingHelper : DelegatingMongoHelper
        {
            public SwitchingHelper(IMongoHelper target) { Target = target; }
            public IMongoHelper Target { get; set; }
            protected override IMongoHelper Current() => Target;
        }
        private sealed class TestHelper : DelegatingMongoHelper
        {
            private readonly IMongoHelper _inner;
            public TestHelper(IMongoHelper inner) { _inner = inner; }
            public int CurrentCalls { get; private set; }
            protected override IMongoHelper Current() { CurrentCalls++; return _inner; }
        }
    }
}
