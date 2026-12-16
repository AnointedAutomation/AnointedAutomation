// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.DataMapper;
using Xunit;

namespace AnointedAutomation.DataMapper.Tests
{
    /// <summary>
    /// Tests for the DataMap class.
    /// </summary>
    public sealed class DataMapTests
    {
        /// <summary>
        /// Create_DuplicateTarget_Throws: proves duplicate target path throws.
        /// </summary>
        [Fact]
        public void Create_DuplicateTarget_Throws()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("source1", "target"),
                FieldMapping.Create("source2", "target")
            };

            DataMapDefinitionException exception = Assert.Throws<DataMapDefinitionException>(() => DataMap.Create(mappings));
            Assert.Contains("Duplicate target path", exception.Problems[0]);
        }

        /// <summary>
        /// Create_ParentChildTargets_Throws: proves parent/child target paths throw.
        /// </summary>
        [Fact]
        public void Create_ParentChildTargets_Throws()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("source1", "parent"),
                FieldMapping.Create("source2", "parent.child")
            };

            DataMapDefinitionException exception = Assert.Throws<DataMapDefinitionException>(() => DataMap.Create(mappings));
            Assert.Contains("is a parent of", exception.Problems[0]);
        }

        /// <summary>
        /// Create_InvalidPathSyntax_Throws: proves invalid array bracket syntax throws.
        /// </summary>
        [Fact]
        public void Create_InvalidPathSyntax_Throws()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("items[]bad", "lines")
            };

            DataMapDefinitionException exception = Assert.Throws<DataMapDefinitionException>(() => DataMap.Create(mappings));
            Assert.Contains("invalid path syntax", exception.Problems[0]);
        }

        /// <summary>
        /// Create_MismatchedArraySegments_Throws: proves mismatched [] counts throw.
        /// </summary>
        [Fact]
        public void Create_MismatchedArraySegments_Throws()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("items[].sku", "lines[].code"),
                FieldMapping.Create("other[].value", "output")
            };

            DataMapDefinitionException exception = Assert.Throws<DataMapDefinitionException>(() => DataMap.Create(mappings));
            Assert.Contains("mismatched array segment counts", exception.Problems[0]);
        }
    }
}