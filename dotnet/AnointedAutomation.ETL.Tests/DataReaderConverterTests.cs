// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{

    public class DataReaderConverterTests
    {
        [Fact]
        public void CreateCsvFromDataReader_RoundTrips()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id");
            table.Columns.Add("note");
            table.Rows.Add("1", "hello,world");
            table.Rows.Add("2", "line1\nline2");

            string dir = Path.Combine(Path.GetTempPath(), "etl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "reader.csv");
            try
            {
                using IDataReader reader = table.CreateDataReader();
                DataReaderConverter.CreateCsvFromDataReader(reader, path, ',');
                DataTable roundTrip = DataTableConverter.ConvertCSVtoDataTable(path, ',');
                Assert.Equal(2, roundTrip.Rows.Count);
                Assert.Equal("hello,world", roundTrip.Rows[0]["note"]);
                Assert.Equal("line1\nline2", roundTrip.Rows[1]["note"]);
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }
    }
}
