// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Data.Common;
using System.Reflection;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Reads a query identifier from commands that expose one.</summary>
public static class SnowflakeCommandInfo
{
    /// <summary>Tries to read a non-empty query identifier from a command.</summary>
    /// <param name="command">Command that may carry a query identifier.</param>
    /// <param name="queryId">Receives the query identifier when present.</param>
    /// <returns>True when a query identifier was read.</returns>
    public static bool TryGetQueryId(DbCommand command, out string? queryId)
    {
        queryId = null;
        string[] propertyNames = { "QueryId", "QueryID", "Query_Id" };
        foreach (string name in propertyNames)
        {
            PropertyInfo? property = command.GetType().GetProperty(
                name,
                BindingFlags.Public | BindingFlags.Instance);
            if (property != null
                && property.PropertyType == typeof(string))
            {
                string? value = property.GetValue(command) as string;
                if (value != null && value.Length > 0)
                {
                    queryId = value;
                    return true;
                }
            }
        }

        return false;
    }
}