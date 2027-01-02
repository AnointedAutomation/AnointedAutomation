// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using AnointedAutomation.Repository.SqlServer;
using Microsoft.Data.SqlClient;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Covers <see cref="SqlServerParameters"/>: values are bound as parameters with types that preserve precision,
    /// datetimekind, GUID, binary and null semantics instead of being interpolated or defaulted.
    /// </summary>
    public class SqlServerParametersTests
    {
        /// <summary>Proves a blank parameter name is refused because it could not be bound unambiguously.</summary>
        [Fact]
        public void Add_BlankName_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => SqlServerParameters.Add(new SqlCommand(), "  ", 1));
        }

        /// <summary>Proves a null command is refused rather than throwing a null reference later.</summary>
        [Fact]
        public void Add_NullCommand_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SqlServerParameters.Add(null!, "@id", 1));
        }

        /// <summary>Proves an explicitly named parameter is added with input direction and the given name.</summary>
        [Fact]
        public void Add_UsesExplicitNameAndInputDirection()
        {
            SqlCommand command = new SqlCommand();

            SqlParameter parameter = SqlServerParameters.Add(command, "@id", 7);

            Assert.Same(parameter, command.Parameters["@id"]);
            Assert.Equal(ParameterDirection.Input, parameter.Direction);
            Assert.Equal(7, parameter.Value);
        }

        /// <summary>
        /// Proves a byte array is sent as VarBinary, using max when it exceeds the 8000-byte inline limit so large
        /// values are not truncated.
        /// </summary>
        [Fact]
        public void Bind_ByteArray_UsesVarBinaryAndMaxWhenLarge()
        {
            SqlCommand small = new SqlCommand();
            SqlServerParameters.Bind(small, new byte[] { 1, 2, 3 });
            Assert.Equal(SqlDbType.VarBinary, small.Parameters["@p0"].SqlDbType);
            Assert.Equal(3, small.Parameters["@p0"].Size);

            SqlCommand large = new SqlCommand();
            SqlServerParameters.Bind(large, new byte[9000]);
            Assert.Equal(SqlDbType.VarBinary, large.Parameters["@p0"].SqlDbType);
            Assert.Equal(-1, large.Parameters["@p0"].Size);
        }

        /// <summary>Proves a char is sent as a single NChar value rather than as a multi-character string.</summary>
        [Fact]
        public void Bind_Char_UsesNCharSizeOne()
        {
            SqlCommand command = new SqlCommand();

            SqlServerParameters.Bind(command, 'x');

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.NChar, parameter.SqlDbType);
            Assert.Equal(1, parameter.Size);
            Assert.Equal("x", parameter.Value);
        }

        /// <summary>Proves a DateTimeOffset is sent as DateTimeOffset so the UTC offset survives the round trip.</summary>
        [Fact]
        public void Bind_DateTimeOffset_UsesDateTimeOffset()
        {
            SqlCommand command = new SqlCommand();
            DateTimeOffset value = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5));

            SqlServerParameters.Bind(command, value);

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.DateTimeOffset, parameter.SqlDbType);
            Assert.Equal(value, (DateTimeOffset)parameter.Value);
        }

        /// <summary>Proves a DateTime is sent as DateTime2 (not the less precise DateTime) and keeps its kind.</summary>
        [Fact]
        public void Bind_DateTime_UsesDateTime2()
        {
            SqlCommand command = new SqlCommand();
            DateTime value = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            SqlServerParameters.Bind(command, value);

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.DateTime2, parameter.SqlDbType);
            Assert.Equal(value, (DateTime)parameter.Value);
        }

        /// <summary>
        /// Proves a decimal keeps precision 38 and its scale, so values with many fractional digits are not rounded
        /// at the parameter boundary.
        /// </summary>
        [Fact]
        public void Bind_Decimal_PreservesPrecisionAndScale()
        {
            SqlCommand command = new SqlCommand();

            SqlServerParameters.Bind(command, 12345678901234567890.123456789m);

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.Decimal, parameter.SqlDbType);
            Assert.Equal(38, parameter.Precision);
            Assert.Equal(9, parameter.Scale);
            Assert.Equal(12345678901234567890.123456789m, (decimal)parameter.Value);
        }

        /// <summary>Proves an enum is sent as its underlying integer value rather than as a string name.</summary>
        [Fact]
        public void Bind_Enum_SendsUnderlyingInteger()
        {
            SqlCommand command = new SqlCommand();

            SqlServerParameters.Bind(command, ParameterKind.Second);

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.Int, parameter.SqlDbType);
            Assert.Equal(2, Convert.ToInt32(parameter.Value, CultureInfo.InvariantCulture));
        }

        /// <summary>Proves a GUID is sent as UniqueIdentifier rather than as a string.</summary>
        [Fact]
        public void Bind_Guid_UsesUniqueIdentifier()
        {
            SqlCommand command = new SqlCommand();
            Guid value = new Guid("11111111-2222-3333-4444-555555555555");

            SqlServerParameters.Bind(command, value);

            SqlParameter parameter = command.Parameters["@p0"];
            Assert.Equal(SqlDbType.UniqueIdentifier, parameter.SqlDbType);
            Assert.Equal(value, (Guid)parameter.Value);
        }

        /// <summary>Proves positional placeholders are named @p0, @p1, ... in the order the values were supplied.</summary>
        [Fact]
        public void Bind_NamesParametersPositionally()
        {
            SqlCommand command = new SqlCommand();

            IReadOnlyList<string> names = SqlServerParameters.Bind(command, "first", 2);

            Assert.Equal(2, names.Count);
            Assert.Equal("@p0", names[0]);
            Assert.Equal("@p1", names[1]);
            Assert.Equal(2, command.Parameters.Count);
        }

        /// <summary>Proves null and DBNull are both sent as SQL NULL instead of being converted to a default value.</summary>
        [Fact]
        public void Bind_NullAndDBNull_SendDBNull()
        {
            SqlCommand command = new SqlCommand();

            SqlServerParameters.Bind(command, null, DBNull.Value);

            Assert.Equal(DBNull.Value, command.Parameters["@p0"].Value);
            Assert.Equal(DBNull.Value, command.Parameters["@p1"].Value);
        }

        /// <summary>
        /// Proves a string over 4000 characters uses max length, and a shorter string gets an explicit size, so the
        /// parameter cannot silently truncate or exceed the column.
        /// </summary>
        [Fact]
        public void Bind_String_SetsSizeAndMaxForLongText()
        {
            SqlCommand small = new SqlCommand();
            SqlServerParameters.Bind(small, "short");
            Assert.Equal(SqlDbType.NVarChar, small.Parameters["@p0"].SqlDbType);
            Assert.Equal(5, small.Parameters["@p0"].Size);

            SqlCommand large = new SqlCommand();
            SqlServerParameters.Bind(large, new string('x', 4001));
            Assert.Equal(-1, large.Parameters["@p0"].Size);
        }
    }

    internal enum ParameterKind
    {
        First = 1,
        Second = 2,
    }
}