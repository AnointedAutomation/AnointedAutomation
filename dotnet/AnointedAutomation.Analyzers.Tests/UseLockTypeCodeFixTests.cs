// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.UseLockTypeCodeFix;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UseLockTypeCodeFixTests
    {
        [Fact]
        public async Task Fixes_FieldAndInitializer()
        {
            string source = """
            class C
            {
                private object {|AA0033:_lock|} = new object();

                public void M() { lock (_lock) { } }
            }
            """;

            string fixedSource = """
            class C
            {
                private System.Threading.Lock _lock = new();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UseLockTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        [Fact]
        public async Task Fixes_FieldAssignedInConstructor()
        {
            string source = """
            class C
            {
                private readonly object {|AA0033:_lock|};

                public C()
                {
                    _lock = new object();
                }

                public void M() { lock (_lock) { } }
            }
            """;

            string fixedSource = """
            class C
            {
                private readonly System.Threading.Lock _lock;

                public C()
                {
                    _lock = new();
                }

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UseLockTypeAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
