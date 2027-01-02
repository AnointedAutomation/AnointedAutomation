// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable disable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake.Tests;


internal sealed class FakeParameter : DbParameter
{
    private object value = DBNull.Value;

    public override DbType DbType { get; set; }

    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    public override bool IsNullable { get; set; }

    public override string ParameterName { get; set; } = string.Empty;

    public override byte Precision { get; set; }

    public override byte Scale { get; set; }

    public override int Size { get; set; }

    public override string SourceColumn { get; set; } = string.Empty;

    public override bool SourceColumnNullMapping { get; set; }

    public string TypeName { get; set; }

    public override object Value
    {
        get => value;
        set
        {
            if (value == null || value is DBNull)
            {
                this.value = DBNull.Value;
            }
            else
            {
                this.value = value;
            }
        }
    }

    public override void ResetDbType()
    {
    }
}

