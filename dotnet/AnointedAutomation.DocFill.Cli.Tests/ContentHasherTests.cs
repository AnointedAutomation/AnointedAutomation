// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers what changes the content hash and what does not.
    /// </summary>
    public class ContentHasherTests
    {
        /// <summary>
        /// Proves a changed body changes the hash.
        /// </summary>
        [Fact]
        public void Hash_ChangesWhenBodyChanges()
        {
            Assert.NotEqual(Hash("int Get() { return 1; }"), Hash("int Get() { return 2; }"));
        }

        /// <summary>
        /// Proves documenting or reformatting a member keeps its hash.
        /// </summary>
        [Fact]
        public void Hash_IgnoresDocCommentAndWhitespace()
        {
            string plain = Hash("int Get() { return 1; }");

            Assert.Equal(plain, Hash("/// <summary>Gets one.</summary>\nint   Get()\r\n{\n    return 1;\n}\n"));
            Assert.Equal(64, plain.Length);
        }

        /// <summary>
        /// Hashes one member declaration.
        /// </summary>
        /// <param name="source">The member source.</param>
        /// <returns>The hash.</returns>
        private static string Hash(string source)
        {
            Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax? member = SyntaxFactory.ParseMemberDeclaration(source);
            Assert.NotNull(member);
            return ContentHasher.Hash(member);
        }
    }
}
