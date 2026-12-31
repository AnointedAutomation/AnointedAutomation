// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.Excel;
using AnointedAutomation.ETL;
using ClosedXML.Excel;
using Xunit;

namespace AnointedAutomation.Adapter.Excel.Tests
{
    /// <summary>Tests for the read-only Excel source adapter.</summary>
    public sealed class ExcelSourceAdapterTests
    {
        /// <summary>Proves a path outside the selected root is rejected before any file is read.</summary>
        [Fact]
        public void AllowedRoot_OutsidePath_Throws()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string outside = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            Assert.Throws<UnauthorizedAccessException>(() => new ExcelSourceAdapter(outside, allowedRoot: root));
        }

        /// <summary>Proves the source cannot write and its name is Excel.</summary>
        [Fact]
        public void Capabilities_ReadOnly_NoWrites()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                Assert.True(source.Capabilities.CanRead);
                Assert.False(source.Capabilities.CanWrite);
                Assert.False(source.Capabilities.CanUpsert);
                Assert.True(source.Capabilities.CanReadBack);
                Assert.False(source.Capabilities.SupportsTransactions);
                Assert.Equal("Excel", source.Name);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a corrupt .xlsx file fails instead of returning an empty result.</summary>
        [Fact]
        public async Task CorruptFile_Throws()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            await File.WriteAllTextAsync(path, "this is not a workbook");
            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path);
                await Assert.ThrowsAnyAsync<Exception>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves schema discovery reads headers from the first visible worksheet.</summary>
        [Fact]
        public async Task DiscoverSchema_ReadsHeaders_FromFirstVisibleSheet()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(1, 3).Value = "Active";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Ada";
                sheet.Cell(2, 3).Value = true;
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path);
                DataSchema schema = await source.DiscoverSchemaAsync(CancellationToken.None);

                Assert.Equal("Contacts", schema.Name);
                Assert.Equal(3, schema.Fields.Count);
                TestHelpers.AssertField(schema, "Id", FieldType.Integer, false);
                TestHelpers.AssertField(schema, "Name", FieldType.String, false);
                TestHelpers.AssertField(schema, "Active", FieldType.Boolean, false);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves duplicate headers are rejected as malformed.</summary>
        [Fact]
        public async Task DuplicateHeaders_Throws()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Id";
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                await Assert.ThrowsAsync<InvalidOperationException>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves an empty file path is rejected.</summary>
        [Fact]
        public void EmptyFilePath_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter(string.Empty));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("   "));
        }

        /// <summary>Proves an empty header is rejected as malformed.</summary>
        [Fact]
        public async Task EmptyHeader_Throws()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = string.Empty;
                sheet.Cell(2, 2).Value = 1L;
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                await Assert.ThrowsAsync<InvalidOperationException>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves the fingerprint is stable for the same workbook and differs when the file changes.</summary>
        [Fact]
        public async Task Fingerprint_StableForSameWorkbook_DiffersForDifferentFile()
        {
            string pathA = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Ada";
            });
            string pathB = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelSourceAdapter sourceA = new ExcelSourceAdapter(pathA);
                ExcelSourceAdapter sourceB = new ExcelSourceAdapter(pathB);

                string first = await sourceA.GetFingerprintAsync(CancellationToken.None);
                string second = await sourceA.GetFingerprintAsync(CancellationToken.None);
                string other = await sourceB.GetFingerprintAsync(CancellationToken.None);

                Assert.Equal(first, second);
                Assert.NotEqual(first, other);
            }
            finally
            {
                DeleteFile(pathA);
                DeleteFile(pathB);
            }
        }

        /// <summary>Proves a formula cell is read as the stored value and is never evaluated.</summary>
        [Fact]
        public async Task FormulaCell_IsNotEvaluated()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Calc";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).FormulaA1 = "=1+1";
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                List<SourceRecord> records = await source.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);
                Assert.Single(records);
                JsonNode? calc = records[0].Data["Calc"];
                Assert.False(calc != null && string.Equals(calc.ToJsonString(), "2", StringComparison.Ordinal));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a hidden worksheet is rejected and the default selection skips hidden sheets.</summary>
        [Fact]
        public async Task HiddenSheet_Throws()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet hidden = workbook.AddWorksheet("Hidden");
                hidden.Cell(1, 1).Value = "Secret";
                hidden.Cell(2, 1).Value = 2L;
                hidden.Visibility = XLWorksheetVisibility.Hidden;
                IXLWorksheet visible = workbook.AddWorksheet("Visible");
                visible.Cell(1, 1).Value = "Id";
                visible.Cell(2, 1).Value = 1L;
            });

            try
            {
                ExcelSourceAdapter named = new ExcelSourceAdapter(path, "Hidden");
                await Assert.ThrowsAsync<InvalidOperationException>(() => named.DiscoverSchemaAsync(CancellationToken.None));
                ExcelSourceAdapter defaultSource = new ExcelSourceAdapter(path);
                DataSchema schema = await defaultSource.DiscoverSchemaAsync(CancellationToken.None);
                Assert.Equal("Visible", schema.Name);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a worksheet name with invalid characters is rejected.</summary>
        [Fact]
        public void InvalidSheetName_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad/Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad*Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad:Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad?Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad[Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad]Name"));
            Assert.Throws<ArgumentException>(() => new ExcelSourceAdapter("x.xlsx", "Bad\\Name"));
        }

        /// <summary>Proves merged header cells are rejected as malformed headers.</summary>
        [Fact]
        public async Task MergedHeader_Throws()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Range(1, 1, 1, 2).Merge();
                sheet.Cell(2, 1).Value = 1L;
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                await Assert.ThrowsAsync<InvalidOperationException>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a missing file fails construction.</summary>
        [Fact]
        public void MissingFile_Throws()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            Assert.Throws<FileNotFoundException>(() => new ExcelSourceAdapter(path));
        }

        /// <summary>Proves a missing worksheet is rejected.</summary>
        [Fact]
        public async Task MissingSheet_Throws()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Nope");
                await Assert.ThrowsAsync<InvalidOperationException>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a non-.xlsx extension is rejected.</summary>
        [Fact]
        public void NonXlsxExtension_Throws()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".csv");
            File.WriteAllText(path, "Id,Name\n1,Ada\n");
            try
            {
                Assert.Throws<NotSupportedException>(() => new ExcelSourceAdapter(path));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a selected range limits reading to that range.</summary>
        [Fact]
        public async Task RangeSelection_ReadsOnlyRange()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Ada";
                sheet.Cell(3, 1).Value = 2L;
                sheet.Cell(3, 2).Value = "Bob";
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts", "A1:B2");
                DataSchema schema = await source.DiscoverSchemaAsync(CancellationToken.None);
                List<SourceRecord> records = await source.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);
                Assert.Equal(2, schema.Fields.Count);
                Assert.Single(records);
                Assert.Equal("1", records[0].Data["Id"]!.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves a large sheet streams every row while type inference stays bounded.</summary>
        [Fact]
        public async Task Read_LargeSheet_ReadsEveryRow()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                for (int row = 2; row <= 61; row++)
                {
                    sheet.Cell(row, 1).Value = row - 1L;
                }
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                DataSchema schema = await source.DiscoverSchemaAsync(CancellationToken.None);
                List<SourceRecord> records = await source.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);
                TestHelpers.AssertField(schema, "Id", FieldType.Integer, false);
                Assert.Equal(60, records.Count);
                Assert.Equal("60", records[59].SourceId);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves null cells become JSON null and are not replaced by a fallback default.</summary>
        [Fact]
        public async Task Read_NullCells_AreJsonNull_NoFallback()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Code";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = Blank.Value;
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                List<SourceRecord> records = await source.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);

                Assert.Single(records);
                Assert.Null(records[0].Data["Code"]);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves rows are read in order with values converted by inferred type and leading zeros preserved.</summary>
        [Fact]
        public async Task Read_StableOrderAndTypeConversion_PreservesLeadingZeros()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Code";
                sheet.Cell(1, 3).Value = "Amount";
                sheet.Cell(2, 1).Value = 3L;
                sheet.Cell(2, 2).Value = "007";
                sheet.Cell(2, 3).Value = 1.5;
                sheet.Cell(3, 1).Value = 1L;
                sheet.Cell(3, 2).Value = "abc";
                sheet.Cell(3, 3).Value = 2.25m;
            });

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                List<SourceRecord> records = await source.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);

                Assert.Equal(2, records.Count);
                Assert.Equal("1", records[0].SourceId);
                Assert.Equal("2", records[1].SourceId);

                JsonObject first = records[0].Data;
                Assert.Equal("007", first["Code"]!.ToString());
                Assert.Equal(1.5m, (decimal)first["Amount"]!);
                JsonObject second = records[1].Data;
                Assert.Equal("abc", second["Code"]!.ToString());
                Assert.Equal(2.25m, (decimal)second["Amount"]!);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        private static void DeleteFile(string path)
        {
            File.Delete(path);
        }
    }
}
