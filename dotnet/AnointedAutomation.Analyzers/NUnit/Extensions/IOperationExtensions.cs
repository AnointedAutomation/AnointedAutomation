// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/IOperationExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class IOperationExtensions
    {
        public static string? GetName(this IOperation @this)
        {
            return @this switch
            {
                IMemberReferenceOperation memberReference => memberReference.Member.Name,
                IInvocationOperation invocation when invocation.TargetMethod is { } targetMethod => targetMethod.Name,
                _ => null
            };
        }

        public static IOperation? GetInstance(this IOperation @this)
        {
            return @this switch
            {
                IMemberReferenceOperation memberReference => memberReference.Instance,
                IInvocationOperation invocation => invocation.Instance,
                _ => null
            };
        }

        public static IEnumerable<IOperation> SplitCallChain(this IOperation @this)
        {
            Stack<IOperation> stack = new Stack<IOperation>();

            IOperation? current = @this;
            while (current != null)
            {
                stack.Push(current);
                current = current.GetInstance();
            }

            return stack;
        }

        public static IOperation? GetArgumentOperation(this IInvocationOperation @this, string parameterName)
        {
            IArgumentOperation? argumentOperation = @this.Arguments.FirstOrDefault(
                argument => argument.Parameter != null && string.Equals(argument.Parameter.Name, parameterName, StringComparison.Ordinal));
            if (argumentOperation == null)
            {
                return null;
            }

            IOperation? argument = argumentOperation.Value;

            if (argument is IConversionOperation { IsImplicit: true, Conversion: { IsUserDefined: false } } conversionOperation)
            {
                argument = conversionOperation.Operand;
            }

            return argument;
        }
    }
}
