// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Compiles and validates filter trees over a registered field set.
    /// </summary>
    public sealed class FilterCompiler<T>
    {
        private const string CompareOrdinalMethodName = "CompareOrdinal";
        private const string EqualsMethodName = "Equals";
        private const char PathSeparator = '/';

        private readonly FieldRegistry<T> _registry;

        /// <summary>
        /// Creates a new FilterCompiler.
        /// </summary>
        /// <param name="registry">The field registry.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> is null.</exception>
        public FilterCompiler(FieldRegistry<T> registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            _registry = registry;
        }

        /// <summary>
        /// Compiles a filter tree into a compiled filter.
        /// </summary>
        /// <param name="root">The root filter node.</param>
        /// <returns>The compiled filter.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="root"/> is null.</exception>
        /// <exception cref="FilterValidationException">Thrown when validation reports errors.</exception>
        public CompiledFilter<T> Compile(FilterNode root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            IReadOnlyList<FilterError> errors = Validate(root);
            if (errors.Count > 0)
            {
                throw new FilterValidationException(errors);
            }

            ParameterExpression param = Expression.Parameter(typeof(T), "x");
            Expression body = BuildNode(root, param);
            Expression<Func<T, bool>> lambda = Expression.Lambda<Func<T, bool>>(body, param);
            Func<T, bool> predicate = lambda.Compile();
            return new CompiledFilter<T>(lambda, predicate);
        }

        /// <summary>
        /// Validates a filter tree and returns all errors.
        /// </summary>
        /// <param name="root">The root filter node.</param>
        /// <returns>A list of validation errors, empty when valid.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="root"/> is null.</exception>
        public IReadOnlyList<FilterError> Validate(FilterNode root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            List<FilterError> errors = new List<FilterError>();
            ValidateNode(root, "root", 1, errors);
            return errors;
        }

        private static Expression BuildComparison(FilterCondition condition, Expression memberAccess, RegisteredField field, bool isString)
        {
            Type valueType = field.ValueType;
            FilterOperator op = condition.Operator;
            StringComparison comparison = condition.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            if (op == FilterOperator.In || op == FilterOperator.NotIn)
            {
                return BuildInExpression(condition, memberAccess, valueType, isString, comparison, op);
            }

            if (op == FilterOperator.Between)
            {
                return BuildBetweenExpression(condition, memberAccess, valueType, isString);
            }

            object? convertedValue = ConvertValue(condition.Values[0], valueType);
            Expression valueConstantSingle = Expression.Constant(convertedValue, valueType);

            if (op == FilterOperator.Equal || op == FilterOperator.NotEqual)
            {
                return BuildEqualityComparison(op, memberAccess, valueConstantSingle, isString, comparison);
            }

            if (op == FilterOperator.GreaterThan || op == FilterOperator.GreaterThanOrEqual || op == FilterOperator.LessThan || op == FilterOperator.LessThanOrEqual)
            {
                return BuildRelationalComparison(op, memberAccess, valueConstantSingle, isString);
            }

            if (op == FilterOperator.Contains || op == FilterOperator.StartsWith || op == FilterOperator.EndsWith)
            {
                return BuildStringMethodComparison(op, memberAccess, valueConstantSingle, comparison);
            }

            throw new ArgumentException("Unsupported filter operator.", nameof(condition));
        }

        private static Expression BuildEqualityComparison(FilterOperator op, Expression memberAccess, Expression valueConstant, bool isString, StringComparison comparison)
        {
            if (op == FilterOperator.Equal)
            {
                if (isString)
                {
                    return Expression.Call(typeof(string), EqualsMethodName, null, memberAccess, valueConstant, Expression.Constant(comparison));
                }
                return Expression.Equal(memberAccess, valueConstant);
            }

            if (isString)
            {
                Expression eq = Expression.Call(typeof(string), EqualsMethodName, null, memberAccess, valueConstant, Expression.Constant(comparison));
                return Expression.Not(eq);
            }
            return Expression.NotEqual(memberAccess, valueConstant);
        }

        private static Expression BuildRelationalComparison(FilterOperator op, Expression memberAccess, Expression valueConstant, bool isString)
        {
            if (op == FilterOperator.GreaterThan)
            {
                if (isString)
                {
                    Expression cmp = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, valueConstant);
                    return Expression.GreaterThan(cmp, Expression.Constant(0));
                }
                return Expression.GreaterThan(memberAccess, valueConstant);
            }

            if (op == FilterOperator.GreaterThanOrEqual)
            {
                if (isString)
                {
                    Expression cmp = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, valueConstant);
                    return Expression.GreaterThanOrEqual(cmp, Expression.Constant(0));
                }
                return Expression.GreaterThanOrEqual(memberAccess, valueConstant);
            }

            if (op == FilterOperator.LessThan)
            {
                if (isString)
                {
                    Expression cmp = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, valueConstant);
                    return Expression.LessThan(cmp, Expression.Constant(0));
                }
                return Expression.LessThan(memberAccess, valueConstant);
            }

            if (isString)
            {
                Expression cmp = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, valueConstant);
                return Expression.LessThanOrEqual(cmp, Expression.Constant(0));
            }
            return Expression.LessThanOrEqual(memberAccess, valueConstant);
        }

        private static Expression BuildStringMethodComparison(FilterOperator op, Expression memberAccess, Expression valueConstant, StringComparison comparison)
        {
            if (op == FilterOperator.Contains)
            {
                return Expression.Call(memberAccess, "Contains", null, valueConstant, Expression.Constant(comparison));
            }

            if (op == FilterOperator.StartsWith)
            {
                return Expression.Call(memberAccess, "StartsWith", null, valueConstant, Expression.Constant(comparison));
            }

            return Expression.Call(memberAccess, "EndsWith", null, valueConstant, Expression.Constant(comparison));
        }

        private static Expression BuildBetweenExpression(FilterCondition condition, Expression memberAccess, Type valueType, bool isString)
        {
            object? lowConverted = ConvertValue(condition.Values[0], valueType);
            object? highConverted = ConvertValue(condition.Values[1], valueType);
            Expression lowConstant = Expression.Constant(lowConverted, valueType);
            Expression highConstant = Expression.Constant(highConverted, valueType);

            Expression lowerBound;
            Expression upperBound;
            if (isString)
            {
                Expression compareLow = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, lowConstant);
                lowerBound = Expression.GreaterThanOrEqual(compareLow, Expression.Constant(0));
                Expression compareHigh = Expression.Call(typeof(string), CompareOrdinalMethodName, null, memberAccess, highConstant);
                upperBound = Expression.LessThanOrEqual(compareHigh, Expression.Constant(0));
            }
            else
            {
                lowerBound = Expression.GreaterThanOrEqual(memberAccess, lowConstant);
                upperBound = Expression.LessThanOrEqual(memberAccess, highConstant);
            }

            return Expression.AndAlso(lowerBound, upperBound);
        }

        private Expression BuildCondition(FilterCondition condition, ParameterExpression param)
        {
            if (!_registry.TryGetField(condition.Field, out RegisteredField? field) || field == null)
            {
                throw new InvalidOperationException("Unknown field '" + condition.Field + "'.");
            }

            ParameterReplacer replacer = new ParameterReplacer(field.Selector.Parameters[0], param);
            Expression memberAccess = replacer.Visit(field.Selector.Body);

            Type valueType = field.ValueType;
            bool isString = valueType == typeof(string);
            FilterOperator op = condition.Operator;

            if (op == FilterOperator.IsNull)
            {
                return Expression.Equal(memberAccess, Expression.Constant(null, memberAccess.Type));
            }

            if (op == FilterOperator.IsNotNull)
            {
                return Expression.NotEqual(memberAccess, Expression.Constant(null, memberAccess.Type));
            }

            bool canBeNull = (!valueType.IsValueType) || (Nullable.GetUnderlyingType(valueType) != null);

            Expression comparison = BuildComparison(condition, memberAccess, field, isString);

            if (canBeNull)
            {
                Expression nullCheck = Expression.Equal(memberAccess, Expression.Constant(null, memberAccess.Type));
                comparison = Expression.Condition(nullCheck, Expression.Constant(false), comparison);
            }

            return comparison;
        }

        private Expression BuildGroup(FilterGroup group, ParameterExpression param)
        {
            Expression? result = null;
            foreach (FilterNode child in group.Children)
            {
                Expression childExpr = BuildNode(child, param);
                if (result == null)
                {
                    result = childExpr;
                }
                else
                {
                    if (group.Operator == LogicalOperator.And)
                    {
                        result = Expression.AndAlso(result, childExpr);
                    }
                    else
                    {
                        result = Expression.OrElse(result, childExpr);
                    }
                }
            }

            if (result == null)
            {
                return Expression.Constant(true);
            }

            return result;
        }

        private static Expression BuildInExpression(FilterCondition condition, Expression memberAccess, Type valueType, bool isString, StringComparison comparison, FilterOperator op)
        {
            Expression? aggregate = null;
            foreach (string value in condition.Values)
            {
                object? converted = ConvertValue(value, valueType);
                Expression valueConstant = Expression.Constant(converted, valueType);
                Expression equality;
                if (isString)
                {
                    equality = Expression.Call(typeof(string), EqualsMethodName, null, memberAccess, valueConstant, Expression.Constant(comparison));
                }
                else
                {
                    equality = Expression.Equal(memberAccess, valueConstant);
                }

                if (aggregate == null)
                {
                    aggregate = equality;
                }
                else
                {
                    aggregate = Expression.OrElse(aggregate, equality);
                }
            }

            if (aggregate == null)
            {
                aggregate = Expression.Constant(false);
            }

            if (op == FilterOperator.NotIn)
            {
                return Expression.Not(aggregate);
            }

            return aggregate;
        }

        private Expression BuildNode(FilterNode node, ParameterExpression param)
        {
            if (node is FilterGroup group)
            {
                return BuildGroup(group, param);
            }

            if (node is FilterCondition condition)
            {
                return BuildCondition(condition, param);
            }

            throw new ArgumentException("Unknown filter node type.", nameof(node));
        }

        private static object? ConvertValue(string value, Type targetType)
        {
            if (!TryConvert(value, targetType, out object? converted))
            {
                throw new InvalidOperationException("Could not convert value '" + value + "' to type '" + targetType.Name + "'.");
            }

            return converted;
        }

        private static bool IsCorrectValueCount(FilterOperator op, int count)
        {
            switch (op)
            {
                case FilterOperator.Between:
                    return count == 2;
                case FilterOperator.In:
                case FilterOperator.NotIn:
                    return count >= 1;
                case FilterOperator.IsNull:
                case FilterOperator.IsNotNull:
                    return count == 0;
                default:
                    return count == 1;
            }
        }

        private static bool IsOperatorSupported(Type valueType, FilterOperator op)
        {
            if (op == FilterOperator.Equal || op == FilterOperator.NotEqual || op == FilterOperator.In || op == FilterOperator.NotIn)
            {
                return true;
            }

            if (op == FilterOperator.GreaterThan || op == FilterOperator.GreaterThanOrEqual || op == FilterOperator.LessThan || op == FilterOperator.LessThanOrEqual || op == FilterOperator.Between)
            {
                bool isBool = valueType == typeof(bool) || Nullable.GetUnderlyingType(valueType) == typeof(bool);
                bool isGuid = valueType == typeof(Guid) || Nullable.GetUnderlyingType(valueType) == typeof(Guid);
                return !(isBool || isGuid);
            }

            if (op == FilterOperator.Contains || op == FilterOperator.StartsWith || op == FilterOperator.EndsWith)
            {
                return valueType == typeof(string);
            }

            if (op == FilterOperator.IsNull || op == FilterOperator.IsNotNull)
            {
                bool isString = valueType == typeof(string);
                bool isNullable = (!valueType.IsValueType) || (Nullable.GetUnderlyingType(valueType) != null);
                return isNullable || isString;
            }

            return false;
        }

        private static bool TryConvert(string value, Type targetType, out object? converted)
        {
            Type? underlying = Nullable.GetUnderlyingType(targetType);
            if (underlying == null)
            {
                underlying = targetType;
            }

            if (underlying == typeof(string))
            {
                converted = value;
                return true;
            }

            if (underlying == typeof(int) || underlying == typeof(long))
            {
                return TryParseIntegral(underlying, value, out converted);
            }

            if (underlying == typeof(decimal))
            {
                if (decimal.TryParse(value, CultureInfo.InvariantCulture, out decimal r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (underlying == typeof(double))
            {
                if (double.TryParse(value, CultureInfo.InvariantCulture, out double r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (underlying == typeof(bool))
            {
                if (bool.TryParse(value, out bool r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset))
            {
                return TryParseTemporal(underlying, value, out converted);
            }

            if (underlying == typeof(Guid))
            {
                if (Guid.TryParse(value, out Guid r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (underlying.IsEnum)
            {
                if (Enum.TryParse(underlying, value, false, out object? e) && Enum.IsDefined(underlying, e))
                {
                    converted = e;
                    return true;
                }

                converted = null;
                return false;
            }

            converted = null;
            return false;
        }

        private static bool TryParseIntegral(Type underlying, string value, out object? converted)
        {
            if (underlying == typeof(int))
            {
                if (int.TryParse(value, CultureInfo.InvariantCulture, out int r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (long.TryParse(value, CultureInfo.InvariantCulture, out long r2)) { converted = r2; return true; }
            converted = null;
            return false;
        }

        private static bool TryParseTemporal(Type underlying, string value, out object? converted)
        {
            if (underlying == typeof(DateTime))
            {
                if (DateTime.TryParse(value, CultureInfo.InvariantCulture, out DateTime r)) { converted = r; return true; }
                converted = null;
                return false;
            }

            if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, out DateTimeOffset r2)) { converted = r2; return true; }
            converted = null;
            return false;
        }

        private void ValidateNode(FilterNode node, string path, int depth, List<FilterError> errors)
        {
            if (depth > 32)
            {
                string? field = null;
                if (node is FilterCondition condition)
                {
                    field = condition.Field;
                }
                errors.Add(new FilterError(path, field, FilterErrorKind.TooDeep, "Filter tree exceeds the maximum depth of 32 levels."));
                return;
            }

            if (node is FilterGroup group)
            {
                if (group.Children.Count == 0)
                {
                    errors.Add(new FilterError(path, null, FilterErrorKind.EmptyGroup, "Filter group must contain at least one child."));
                }

                for (int i = 0; i < group.Children.Count; i++)
                {
                    ValidateNode(group.Children[i], path + PathSeparator + i.ToString(), depth + 1, errors);
                }
            }
            else if (node is FilterCondition condition)
            {
                ValidateCondition(condition, path, errors);
            }
        }

        private void ValidateCondition(FilterCondition condition, string path, List<FilterError> errors)
        {
            if (!_registry.TryGetField(condition.Field, out RegisteredField? field) || field == null)
            {
                errors.Add(new FilterError(path, condition.Field, FilterErrorKind.UnknownField, "Unknown field '" + condition.Field + "'."));
                return;
            }

            if (!IsOperatorSupported(field.ValueType, condition.Operator))
            {
                errors.Add(new FilterError(path, condition.Field, FilterErrorKind.UnsupportedOperator, "Operator '" + condition.Operator.ToString() + "' is not supported for type '" + field.ValueType.Name + "'."));
            }

            if (!IsCorrectValueCount(condition.Operator, condition.Values.Count))
            {
                errors.Add(new FilterError(path, condition.Field, FilterErrorKind.WrongValueCount, "Operator '" + condition.Operator.ToString() + "' requires a specific number of values, but " + condition.Values.Count.ToString() + " were provided."));
            }

            if (condition.Values.Count > 0)
            {
                foreach (string value in condition.Values)
                {
                    if (!TryConvert(value, field.ValueType, out _))
                    {
                        errors.Add(new FilterError(path, condition.Field, FilterErrorKind.ConversionFailed, "Could not convert value '" + value + "' to type '" + field.ValueType.Name + "'."));
                    }
                }
            }
        }

        private sealed class ParameterReplacer : ExpressionVisitor
        {
            private readonly ParameterExpression _from;
            private readonly ParameterExpression _to;

            public ParameterReplacer(ParameterExpression from, ParameterExpression to)
            {
                _from = from;
                _to = to;
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                if (node == _from)
                {
                    return _to;
                }

                return base.VisitParameter(node);
            }
        }
    }
}