// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using AnointedAutomation.Freestanding;
using AnointedAutomation.Freestanding.CodeGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.CodeGen
{
    public class CodeGeneratorTests
    {
        [Fact]
        public void UnknownOperation_ReturnsCodeGenError_NoCode()
        {
            string source = @"
class C {
    public static int M(int x) {
        try { return x; } catch { return 0; }
    }
}";
            CSharpCompilation compilation = CreateCompilation(source);
            FreestandingValidationResult validated = FreestandingValidator.Validate(compilation);
            CodeGenResult result = CodeGenerator.Generate(validated, compilation);
            Assert.NotEmpty(result.Errors);
            Assert.Empty(result.Functions);
        }

        private static CSharpCompilation CreateCompilation(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
            return CSharpCompilation.Create("test", new[] { tree }, new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }
    }
}
