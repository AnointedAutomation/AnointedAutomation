// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class FileNameMatchesTypeAnalyzerTests
    {
        [Fact]
        public async Task FileNameMatchesType_Reports()
        {
            string source = @"class {|AA0032:C|}
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FileNameMatchesTypeAnalyzer>(source);
        }

        [Fact]
        public async Task FileNameMatchesType_StaysQuiet_WhenFileNameMatches()
        {
            string source = @"namespace MyProject;

class MyProject
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("MyProject.cs", source);
        }

        [Fact]
        public async Task FileNameMatchesType_StaysQuiet_WhenGeneratedCode()
        {
            string source = @"class C
{
    void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("X.g.cs", source);
        }
    }
}