// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0007 reports a property or field whose name does not follow the Anointed hybrid casing, and stays quiet
    /// on the shapes the rule leaves to the attribute, the base type or the backing-field convention.
    /// </summary>
    public class HybridMemberCasingAnalyzerTests
    {

        /// <summary>
        /// Proves an array counts as a reference type, so a PascalCase array property is compliant.
        /// </summary>
        [Fact]
        public async Task ArrayProperty_NoDiagnostic()
        {
            string source = @"class C
{
    public int[] Values { get; set; } = new int[0];
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a member that mirrors a stored name through <c>[BsonElement]</c> keeps its own name.
        /// </summary>
        [Fact]
        public async Task BsonElementAttribute_NoDiagnostic()
        {
            string source = @"namespace MongoDB.Bson.Serialization.Attributes
{
    public sealed class BsonElementAttribute : System.Attribute
    {
        public BsonElementAttribute(string name) { }
    }
}

class C
{
    [MongoDB.Bson.Serialization.Attributes.BsonElement(""id"")]
    public int Id { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a camelCase value-type property is already compliant.
        /// </summary>
        [Fact]
        public async Task CamelValueProperty_NoDiagnostic()
        {
            string source = @"class C
{
    public int count { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a const is not checked, because it is a constant and not a member of the instance shape.
        /// </summary>
        [Fact]
        public async Task ConstField_NoDiagnostic()
        {
            string source = @"class C
{
    public const int MaxValue = 10;
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>[DataMember]</c> with a Name mirrors a wire name, so the member is skipped.
        /// </summary>
        [Fact]
        public async Task DataMemberWithName_NoDiagnostic()
        {
            string source = @"namespace System.Runtime.Serialization
{
    public sealed class DataMemberAttribute : System.Attribute
    {
        public string? Name { get; set; }
    }
}

class C
{
    [System.Runtime.Serialization.DataMember(Name = ""id"")]
    public int Id { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves an enum counts as a value type, so an enum property is camelCase.
        /// </summary>
        [Fact]
        public async Task EnumProperty_Reports()
        {
            string source = @"enum MyEnum
{
    First
}

class C
{
    public MyEnum {|AA0007:Status|} { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is not checked.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"class C
{
    public int Count { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<HybridMemberCasingAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves a member that mirrors a JSON name through <c>[JsonProperty]</c> keeps its own name.
        /// </summary>
        [Fact]
        public async Task JsonPropertyAttribute_NoDiagnostic()
        {
            string source = @"class JsonPropertyAttribute : System.Attribute
{
    public JsonPropertyAttribute(string name) { }
}

class C
{
    [JsonProperty(""x"")]
    public string X { get; set; } = """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a generic reference type counts as a reference type, so a PascalCase list property is compliant.
        /// </summary>
        [Fact]
        public async Task ListProperty_NoDiagnostic()
        {
            string source = @"using System.Collections.Generic;

class C
{
    public List<int> Items { get; set; } = new List<int>();
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves the message names the member, the expected name, the kind of type and the casing, so the developer
        /// knows what to write without opening the rule page.
        /// </summary>
        [Fact]
        public async Task Message_NamesMemberExpectedNameKindAndCasing()
        {
            string source = @"enum MyEnum
{
    First
}

class C
{
    public MyEnum Status { get; set; }
}";

            CSharpAnalyzerTest<HybridMemberCasingAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<HybridMemberCasingAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.Rule7, DiagnosticSeverity.Warning)
                    .WithLocation(8, 19)
                    .WithArguments("Status", "status", "value-type", "camelCase"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves a nullable value type is judged by its underlying type, so <c>DateTime?</c> is camelCase.
        /// </summary>
        [Fact]
        public async Task NullableValueProperty_Reports()
        {
            string source = @"class C
{
    public System.DateTime? {|AA0007:CreatedAt|} { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves an override and an interface implementation are not checked, because the base declaration decides.
        /// </summary>
        [Fact]
        public async Task OverrideAndInterfaceImplementation_NoDiagnostic()
        {
            string source = @"interface I
{
    int Count { get; }
}

class Base : I
{
    public virtual int Count => 1;
}

class Derived : Base
{
    public override int Count => 2;
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves an explicit interface implementation is not checked: its name is fixed by the interface (issue 1724).
        /// </summary>
        [Fact]
        public async Task ExplicitInterfaceImplementation_NoDiagnostic()
        {
            string source = @"interface I
{
    bool IsDirty { get; }
}

class C : I
{
    private bool _dirty;

    bool I.IsDirty => _dirty;
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a PascalCase reference-type property is already compliant.
        /// </summary>
        [Fact]
        public async Task PascalReferenceProperty_NoDiagnostic()
        {
            string source = @"class C
{
    public string Name { get; set; } = """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a private field of a class with no interface is still checked, so the skip does not hide a plain
        /// field.
        /// </summary>
        [Fact]
        public async Task PrivateFieldOfClassWithoutInterface_Reports()
        {
            string source = @"class C
{
    private int {|AA0007:Count|};
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a private field of a type that implements an interface is not checked, because it is often the state
        /// behind that implementation.
        /// </summary>
        [Fact]
        public async Task PrivateFieldOfInterfaceImplementation_NoDiagnostic()
        {
            string source = @"interface I
{
    int Read();
}

class C : I
{
    private int Count;

    public int Read()
    {
        return Count;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a private field with the backing-field prefix is not checked.
        /// </summary>
        [Fact]
        public async Task PrivateUnderscoreField_NoDiagnostic()
        {
            string source = @"class C
{
    private int _count;
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a record positional member is checked through its property: <c>int Count</c> is camelCase.
        /// </summary>
        [Fact]
        public async Task RecordPositional_Reports()
        {
            string source = @"namespace System.Runtime.CompilerServices
{
    public static class IsExternalInit { }
}

record R(int {|AA0007:Count|});";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves every member of a struct is camelCase, so a string property in a struct reports.
        /// </summary>
        [Fact]
        public async Task ReferenceMemberInStruct_Reports()
        {
            string source = @"struct S
{
    public string {|AA0007:Name|} { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a reference-type property in a class is PascalCase, so <c>name</c> reports.
        /// </summary>
        [Fact]
        public async Task ReferencePropertyInClass_Reports()
        {
            string source = @"class C
{
    public string {|AA0007:name|} { get; set; } = """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves the <c>aa0007.skip_attributes</c> option adds an attribute the defaults do not name.
        /// </summary>
        [Fact]
        public async Task SkipAttributesOption_NoDiagnostic()
        {
            string source = @"class MirrorAttribute : System.Attribute
{
    public MirrorAttribute(string name) { }
}

class C
{
    [Mirror(""id"")]
    public string Id { get; set; } = """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(
                source,
                settings: "aa0007.skip_attributes = MirrorAttribute");
        }

        /// <summary>
        /// Proves a static property is not checked, because it is not part of the instance shape.
        /// </summary>
        [Fact]
        public async Task StaticProperty_NoDiagnostic()
        {
            string source = @"class C
{
    public static int Count { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves a type parameter constrained to a value type counts as a value type, so the member is camelCase.
        /// </summary>
        [Fact]
        public async Task StructConstrainedTypeParameter_Reports()
        {
            string source = @"class C<T> where T : struct
{
    public T {|AA0007:Value|} { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }

        /// <summary>
        /// Proves an unconstrained type parameter is not judged, because its casing cannot be decided.
        /// </summary>
        [Fact]
        public async Task UnconstrainedTypeParameter_NoDiagnostic()
        {
            string source = @"class C<T>
{
    public T Value { get; set; } = default!;
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }
        /// <summary>
        /// Proves a value-type property in a class is camelCase, so <c>Count</c> reports.
        /// </summary>
        [Fact]
        public async Task ValueTypePropertyInClass_Reports()
        {
            string source = @"class C
{
    public int {|AA0007:Count|} { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<HybridMemberCasingAnalyzer>(source);
        }
    }
}
