// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0031 reports foreach loops that only filter the loop variable with an if.
    /// </summary>
    public class LoopWhereAnalyzerTests
    {
        /// <summary>
        /// Proves a foreach with a single filtering if is reported.
        /// </summary>
        [Fact]
        public async Task ForeachSingleIf_Reports()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values)
    {
        {|AA0031:foreach|} (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves an if with an else is not reported.
        /// </summary>
        [Fact]
        public async Task IfWithElse_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values)
    {
        foreach (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
            else
            {
                System.Console.WriteLine();
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves a span iteration is not reported.
        /// </summary>
        [Fact]
        public async Task Span_NoReport()
        {
            string source = @"using System;

class C
{
    void M(Span<int> values)
    {
        foreach (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves a body containing await is not reported.
        /// </summary>
        [Fact]
        public async Task AwaitInBody_NoReport()
        {
            string source = @"using System.Collections.Generic;
using System.Threading.Tasks;

class C
{
    async Task M(IEnumerable<int> values)
    {
        foreach (int value in values)
        {
            if (value > 0)
            {
                await Task.Delay(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves a body with two statements is not reported.
        /// </summary>
        [Fact]
        public async Task TwoStatements_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values)
    {
        foreach (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
            System.Console.WriteLine(value);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is skipped.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values)
    {
        foreach (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<LoopWhereAnalyzer>("Thing.g.cs", source);
        }

        /// <summary>
        /// Proves test projects are still analyzed.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values)
    {
        {|AA0031:foreach|} (int value in values)
        {
            if (value > 0)
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source, assemblyName: "MyProject.Tests");
        }

        /// <summary>
        /// Proves an if whose condition declares a variable with out is not reported.
        /// </summary>
        [Fact]
        public async Task OutDeclarationInCondition_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<string> values)
    {
        foreach (string value in values)
        {
            if (int.TryParse(value, out int number) && number > 0)
            {
                System.Console.WriteLine(number);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves an if whose condition declares a variable with a pattern is not reported.
        /// </summary>
        [Fact]
        public async Task PatternDeclarationInCondition_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<object> values)
    {
        foreach (object value in values)
        {
            if (value is int number && number > 0)
            {
                System.Console.WriteLine(number);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves an if whose condition uses an in parameter is not reported.
        /// </summary>
        [Fact]
        public async Task InParameterInCondition_NoReport()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values, in int threshold)
    {
        foreach (int value in values)
        {
            if (value > threshold)
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }

        /// <summary>
        /// Proves an if whose condition uses a ref struct is not reported.
        /// </summary>
        [Fact]
        public async Task RefStructInCondition_NoReport()
        {
            string source = @"using System;
using System.Collections.Generic;

class C
{
    void M(IEnumerable<int> values, ReadOnlySpan<int> allowed)
    {
        foreach (int value in values)
        {
            if (allowed.Contains(value))
            {
                System.Console.WriteLine(value);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<LoopWhereAnalyzer>(source);
        }
    }
}
