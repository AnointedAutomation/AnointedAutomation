// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Linq;
using AnointedAutomation.ETL;
using ClosedXML.Excel;
using Xunit;

namespace AnointedAutomation.Adapter.Excel.Tests
{
    /// <summary>Shared test helpers for Excel adapter tests.</summary>
    public static class TestHelpers
    {
        /// <summary>Asserts a schema field has the expected name, type, and required flag.</summary>
        public static void AssertField(DataSchema schema, string name, FieldType type, bool required)
        {
            FieldSchema field = schema.Fields.Single(f => string.Equals(f.Name, name, StringComparison.Ordinal));
            Assert.Equal(type, field.Type);
            Assert.Equal(required, field.Required);
        }

        /// <summary>Creates a temporary .xlsx workbook, applies a setup action, saves it, and returns the path.</summary>
        public static string CreateWorkbook(Action<XLWorkbook> setup)
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            using (XLWorkbook workbook = new XLWorkbook())
            {
                setup(workbook);
                workbook.SaveAs(path);
            }

            return path;
        }
    }
}
