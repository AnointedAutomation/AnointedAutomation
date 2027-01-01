// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Reflection;
using Microsoft.Data.SqlClient;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Binds parameter values to a SQL Server command without interpolating them into the command text.
    /// Placeholders in the text are named <c>@p0</c>, <c>@p1</c>, ... and are matched positionally.
    /// Decimal scale, datetime2, datetimeoffset, GUID, varbinary and NULL values are preserved.
    /// </summary>
    public static class SqlServerParameters
    {
        private static readonly Dictionary<Type, Action<SqlParameter, object>> TypeHandlers =
            new Dictionary<Type, Action<SqlParameter, object>>
            {
                { typeof(string), (parameter, value) =>
                    {
                        string text = (string)value;
                        parameter.SqlDbType = SqlDbType.NVarChar;
                        parameter.Size = text.Length > 4000 ? -1 : text.Length;
                    } },
                { typeof(decimal), (parameter, value) =>
                    {
                        decimal amount = (decimal)value;
                        parameter.SqlDbType = SqlDbType.Decimal;
                        parameter.Precision = 38;
                        parameter.Scale = DecimalScale(amount);
                    } },
                { typeof(double), (parameter, value) => parameter.SqlDbType = SqlDbType.Float },
                { typeof(float), (parameter, value) => parameter.SqlDbType = SqlDbType.Real },
                { typeof(bool), (parameter, value) => parameter.SqlDbType = SqlDbType.Bit },
                { typeof(byte), (parameter, value) => parameter.SqlDbType = SqlDbType.TinyInt },
                { typeof(short), (parameter, value) => parameter.SqlDbType = SqlDbType.SmallInt },
                { typeof(int), (parameter, value) => parameter.SqlDbType = SqlDbType.Int },
                { typeof(long), (parameter, value) => parameter.SqlDbType = SqlDbType.BigInt },
                { typeof(DateTimeOffset), (parameter, value) => parameter.SqlDbType = SqlDbType.DateTimeOffset },
                { typeof(DateTime), (parameter, value) => parameter.SqlDbType = SqlDbType.DateTime2 },
                { typeof(Guid), (parameter, value) => parameter.SqlDbType = SqlDbType.UniqueIdentifier },
                { typeof(byte[]), (parameter, value) =>
                    {
                        byte[] bytes = (byte[])value;
                        parameter.SqlDbType = SqlDbType.VarBinary;
                        parameter.Size = bytes.Length > 8000 ? -1 : bytes.Length;
                    } },
                { typeof(char), (parameter, value) =>
                    {
                        parameter.Value = value.ToString();
                        parameter.SqlDbType = SqlDbType.NChar;
                        parameter.Size = 1;
                    } },
            };

        /// <summary>
        /// Adds a single named input parameter without touching the command text.
        /// </summary>
        /// <param name="command">The command to bind to.</param>
        /// <param name="name">The parameter name, including the leading <c>@</c>.</param>
        /// <param name="value">The parameter value.</param>
        /// <returns>The parameter that was added.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="command"/> or <paramref name="name"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
        public static SqlParameter Add(SqlCommand command, string name, object? value)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            SqlParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Direction = ParameterDirection.Input;
            ConfigureParameter(parameter, value);
            command.Parameters.Add(parameter);
            return parameter;
        }

        /// <summary>
        /// Binds positional <c>@pN</c> parameters to the command and returns the parameter names that were added.
        /// </summary>
        /// <param name="command">The command to bind to.</param>
        /// <param name="values">The parameter values, in placeholder order.</param>
        /// <returns>The parameter names added to the command.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="command"/> is null.</exception>
        public static IReadOnlyList<string> Bind(SqlCommand command, params object?[] values)
        {
            ArgumentNullException.ThrowIfNull(command);

            List<string> names = new List<string>(values.Length);
            for (int index = 0; index < values.Length; index++)
            {
                string name = "@p" + index.ToString(CultureInfo.InvariantCulture);
                SqlParameter parameter = command.CreateParameter();
                parameter.ParameterName = name;
                parameter.Direction = ParameterDirection.Input;
                ConfigureParameter(parameter, values[index]);
                command.Parameters.Add(parameter);
                names.Add(name);
            }

            return names;
        }

        private static void ConfigureParameter(SqlParameter parameter, object? value)
        {
            parameter.Value = value == null || value == DBNull.Value ? DBNull.Value : value;

            if (value == null || value == DBNull.Value)
            {
                return;
            }

            Type type = value.GetType();

            if (type.IsEnum)
            {
                parameter.Value = Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture);
                parameter.SqlDbType = SqlDbType.Int;
                return;
            }

            if (TypeHandlers.TryGetValue(type, out Action<SqlParameter, object>? handler))
            {
                handler(parameter, value);
            }

            // Any other type is sent as-is; the provider attempts conversion. No fallback value is substituted.
        }

        private static byte DecimalScale(decimal value)
        {
            return BitConverter.GetBytes(decimal.GetBits(value)[3])[2];
        }
    }
}