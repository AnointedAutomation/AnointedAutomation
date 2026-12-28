// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    internal static class SymbolTypes
    {
        internal static ITypeSymbol? TypeOf(ISymbol? symbol)
        {
            switch (symbol)
            {
                case ILocalSymbol local:
                    return local.Type;
                case IFieldSymbol field:
                    return field.Type;
                case IPropertySymbol property:
                    return property.Type;
                case IParameterSymbol parameter:
                    return parameter.Type;
                case IEventSymbol eventSymbol:
                    return eventSymbol.Type;
                default:
                    return null;
            }
        }
    }
}
