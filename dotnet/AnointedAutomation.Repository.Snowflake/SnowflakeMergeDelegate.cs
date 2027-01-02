// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Executes generated MERGE SQL. The production delegate runs it on Snowflake.</summary>
/// <typeparam name="T">Source row type.</typeparam>
public delegate Task<SnowflakeExecutionResult> SnowflakeMergeDelegate<T>(
    SnowflakeMergeRequest<T> request,
    string mergeSql,
    IReadOnlyList<SnowflakeParameter> parameters,
    CancellationToken cancellationToken);
