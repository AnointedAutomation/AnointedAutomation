// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0008 reports only symbols that truly lack an XML doc comment, and that documented symbols are not
    /// reported.
    /// </summary>
    public class DocCommentAnalyzerTests
    {
        /// <summary>
        /// Probes that an undocumented class reports AA0008.
        /// </summary>
        [Fact]
        public async Task UndocumentedClass_Reports()
        {
            string source = @"
class C
{
    void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DocCommentAnalyzer>(source);
        }

        /// <summary>
        /// Probes that a documented class does not report AA0008.
        /// </summary>
        [Fact]
        public async Task DocumentedClass_NoDiagnostic()
        {
            string source = @"
/// <summary>A documented class.</summary>
class C
{
    /// <summary>A documented method.</summary>
    void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DocCommentAnalyzer>(source);
        }

        /// <summary>
        /// Probes that an undocumented property reports AA0008.
        /// </summary>
        [Fact]
        public async Task UndocumentedProperty_Reports()
        {
            string source = @"
class C
{
    /// <summary>A documented property.</summary>
    public string Documented { get; set; }

    public string Undocumented { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DocCommentAnalyzer>(source);
        }
    }
}
