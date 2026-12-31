// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public static class SymbolNames
    {
        public static string ForMethod(IMethodSymbol method)
        {
            if (method == null)
            {
                throw new ArgumentNullException("method");
            }
            StringBuilder builder = new StringBuilder();
            if (method.ContainingNamespace != null && !string.Equals(method.ContainingNamespace.Name, string.Empty, StringComparison.Ordinal))
            {
                builder.Append(method.ContainingNamespace.ToDisplayString());
                builder.Append('.');
            }
            if (method.ContainingType != null)
            {
                builder.Append(method.ContainingType.Name);
                builder.Append('.');
            }
            builder.Append(method.Name);
            builder.Append('(');
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                if (i > 0) builder.Append(',');
                builder.Append(method.Parameters[i].Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            }
            builder.Append(')');
            return builder.ToString();
        }

        public static string ForMethod(string namespaceName, string typeName, string methodName, params string[] parameterTypeNames)
        {
            StringBuilder builder = new StringBuilder();
            if (!string.IsNullOrEmpty(namespaceName))
            {
                builder.Append(namespaceName);
                builder.Append('.');
            }
            builder.Append(typeName);
            builder.Append('.');
            builder.Append(methodName);
            builder.Append('(');
            if (parameterTypeNames != null)
            {
                for (int i = 0; i < parameterTypeNames.Length; i++)
                {
                    if (i > 0) builder.Append(',');
                    builder.Append(parameterTypeNames[i]);
                }
            }
            builder.Append(')');
            return builder.ToString();
        }
    }
}
