// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// Walks the operations of a reachable method body and reports unsupported constructs.
    /// </summary>
    public sealed class SubsetWalker : OperationWalker
    {
        private const string Id2003 = "AA2003";
        private const string Msg2003 = "Throw, try, catch, finally, using or lock.";
        private const string Id2004 = "AA2004";
        private const string Msg2004 = "Reflection, typeof, GetType or dynamic.";
        private const string Id2005 = "AA2005";
        private const string Msg2005 = "Implicit allocation.";
        private const string Id2008 = "AA2008";
        private const string Msg2008 = "Unsupported statement or expression.";

        private readonly IReadOnlyCollection<string> allowedExternSymbols;
        private readonly List<FreestandingDiagnostic> diagnostics;

        /// <summary>
        /// Creates the walker.
        /// </summary>
        public SubsetWalker(List<FreestandingDiagnostic> diagnostics, IReadOnlyCollection<string> allowedExternSymbols)
        {
            if (diagnostics == null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            if (allowedExternSymbols == null)
            {
                throw new ArgumentNullException(nameof(allowedExternSymbols));
            }

            this.allowedExternSymbols = allowedExternSymbols;
            this.diagnostics = diagnostics;
        }

        private void Report(string id, string message, SyntaxNode syntax)
        {
            if (syntax == null)
            {
                return;
            }

            Location loc = syntax.GetLocation();
            FileLinePositionSpan span = loc.GetLineSpan();
            diagnostics.Add(new FreestandingDiagnostic(
                id,
                message,
                span.Path,
                span.StartLinePosition.Line + 1,
                span.StartLinePosition.Character + 1));
        }

        private static bool IsIntrinsic(IMethodSymbol method)
        {
            if (method == null)
            {
                return false;
            }

            return method.GetAttributes().Any(ad => ad.AttributeClass != null && string.Equals(ad.AttributeClass.Name, "IntrinsicAttribute", StringComparison.Ordinal));
        }

        private static bool IsExternSymbol(IMethodSymbol method)
        {
            if (method == null)
            {
                return false;
            }

            return method.GetAttributes().Any(ad => ad.AttributeClass != null && string.Equals(ad.AttributeClass.Name, "ExternSymbolAttribute", StringComparison.Ordinal));
        }

        private static bool HasSource(IMethodSymbol method)
        {
            if (method == null)
            {
                return false;
            }

            return method.DeclaringSyntaxReferences.Length > 0;
        }

        private static bool IsSupportedType(ITypeSymbol type)
        {
            if (type == null)
            {
                return false;
            }

            if (type is IPointerTypeSymbol pt)
            {
                return IsSupportedType(pt.PointedAtType);
            }

            if (type.TypeKind == TypeKind.Enum)
            {
                ITypeSymbol? underlying = ((INamedTypeSymbol)type).EnumUnderlyingType;
                return IsSupportedPrimitive(underlying);
            }

            if (type is not INamedTypeSymbol named)
            {
                return false;
            }

            if (named.IsGenericType)
            {
                return false;
            }

            if (named.TypeKind == TypeKind.Struct)
            {
                return AreStructFieldsSupported(named);
            }

            // primitives
            return IsSupportedPrimitive(type);
        }

        private static bool AreStructFieldsSupported(INamedTypeSymbol named)
        {
            return named.GetMembers().OfType<IFieldSymbol>().All(field => IsSupportedType(field.Type));
        }

        private static readonly HashSet<SpecialType> SupportedPrimitives = new HashSet<SpecialType>
        {
            SpecialType.System_Boolean,
            SpecialType.System_SByte,
            SpecialType.System_Byte,
            SpecialType.System_Int16,
            SpecialType.System_UInt16,
            SpecialType.System_Int32,
            SpecialType.System_UInt32,
            SpecialType.System_Int64,
            SpecialType.System_UInt64,
            SpecialType.System_IntPtr,
            SpecialType.System_UIntPtr,
        };

        private static bool IsSupportedPrimitive(ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            return SupportedPrimitives.Contains(type.SpecialType);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitConversion(IConversionOperation operation)
        {
            IConversionOperation conv = operation;

            ITypeSymbol? targetType = conv.Type;
            if (targetType != null && (targetType.SpecialType == SpecialType.System_Object || targetType.TypeKind == TypeKind.Interface))
            {
                Report("AA2001", "Boxing or conversion to object or interface.", operation.Syntax);
            }

            base.VisitConversion(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitAnonymousFunction(IAnonymousFunctionOperation operation)
        {
            Report("AA2002", "Lambda, anonymous method, local function capture or delegate.", operation.Syntax);
            base.VisitAnonymousFunction(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitDelegateCreation(IDelegateCreationOperation operation)
        {
            Report("AA2002", "Lambda, anonymous method, local function capture or delegate.", operation.Syntax);
            base.VisitDelegateCreation(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitLocalFunction(ILocalFunctionOperation operation)
        {
            Report("AA2002", "Lambda, anonymous method, local function capture or delegate.", operation.Syntax);
            base.VisitLocalFunction(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitThrow(IThrowOperation operation)
        {
            Report(Id2003, Msg2003, operation.Syntax);
            base.VisitThrow(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitTry(ITryOperation operation)
        {
            Report(Id2003, Msg2003, operation.Syntax);
            base.VisitTry(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitUsing(IUsingOperation operation)
        {
            Report(Id2003, Msg2003, operation.Syntax);
            base.VisitUsing(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitLock(ILockOperation operation)
        {
            Report(Id2003, Msg2003, operation.Syntax);
            base.VisitLock(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitTypeOf(ITypeOfOperation operation)
        {
            Report(Id2004, Msg2004, operation.Syntax);
            base.VisitTypeOf(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitObjectCreation(IObjectCreationOperation operation)
        {
            ITypeSymbol? type = operation.Type;
            if (type != null && type.TypeKind == TypeKind.Class)
            {
                Report(Id2005, Msg2005, operation.Syntax);
            }

            if (type is IArrayTypeSymbol)
            {
                Report(Id2005, Msg2005, operation.Syntax);
            }

            base.VisitObjectCreation(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitArrayCreation(IArrayCreationOperation operation)
        {
            Report(Id2005, Msg2005, operation.Syntax);
            base.VisitArrayCreation(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitLiteral(ILiteralOperation operation)
        {
            if (operation.Type != null && operation.Type.SpecialType == SpecialType.System_String)
            {
                Report(Id2005, Msg2005, operation.Syntax);
            }

            base.VisitLiteral(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitInterpolatedString(IInterpolatedStringOperation operation)
        {
            Report(Id2005, Msg2005, operation.Syntax);
            base.VisitInterpolatedString(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitCollectionExpression(ICollectionExpressionOperation operation)
        {
            Report(Id2005, Msg2005, operation.Syntax);
            base.VisitCollectionExpression(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitBinaryOperator(IBinaryOperation operation)
        {
            if (operation.OperatorKind == BinaryOperatorKind.Add &&
                (operation.LeftOperand.Type != null && operation.LeftOperand.Type.SpecialType == SpecialType.System_String ||
                 operation.RightOperand.Type != null && operation.RightOperand.Type.SpecialType == SpecialType.System_String))
            {
                Report(Id2005, Msg2005, operation.Syntax);
            }

            // switch expression handled elsewhere
            base.VisitBinaryOperator(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitSwitch(ISwitchOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitSwitch(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitSwitchExpression(ISwitchExpressionOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitSwitchExpression(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitForEachLoop(IForEachLoopOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitForEachLoop(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitAwait(IAwaitOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitAwait(operation);
        }

        /// <summary>Visits the operation.</summary>
        public override void VisitIsPattern(IIsPatternOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitIsPattern(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitTuple(ITupleOperation operation)
        {
            Report(Id2008, Msg2008, operation.Syntax);
            base.VisitTuple(operation);
        }



        /// <summary>Visits the operation.</summary>
        public override void VisitInvocation(IInvocationOperation operation)
        {
            IMethodSymbol method = operation.TargetMethod;

            // generic method
            if (method.IsGenericMethod)
            {
                Report("AA2007", "Unsupported type.", operation.Syntax);
            }

            CheckVirtualInvocation(method, operation);

            // GetType
            if (string.Equals(method.Name, "GetType", StringComparison.Ordinal) && method.ContainingType != null && method.ContainingType.SpecialType == SpecialType.System_Object)
            {
                Report(Id2004, Msg2004, operation.Syntax);
            }

            // GetType
            if (string.Equals(method.Name, "GetType", StringComparison.Ordinal) && method.ContainingType != null && method.ContainingType.SpecialType == SpecialType.System_Object)
            {
                Report(Id2004, Msg2004, operation.Syntax);
            }

            // external call check
            CheckExternalCall(method, operation);

            // reflection heuristic: namespace System.Reflection
            if (method.ContainingNamespace != null && method.ContainingNamespace.ToDisplayString().StartsWith("System.Reflection", StringComparison.Ordinal))
            {
                Report(Id2004, Msg2004, operation.Syntax);
            }

            base.VisitInvocation(operation);
        }


        /// <summary>Visits the operation.</summary>
        public override void VisitVariableDeclaration(IVariableDeclarationOperation operation)
        {
            foreach (IVariableDeclaratorOperation decl in operation.Declarators)
            {
                ValidateDeclarator(decl, operation);
            }

            base.VisitVariableDeclaration(operation);
        }

        private void ValidateDeclarator(IVariableDeclaratorOperation decl, IVariableDeclarationOperation operation)
        {
            if (decl.Symbol == null)
            {
                return;
            }

            ITypeSymbol type = decl.Symbol.Type;
            if (!IsSupportedType(type))
            {
                SyntaxNode reportNode = GetDeclaratorSyntax(decl, operation);
                Report("AA2007", "Unsupported type.", reportNode);
            }

            if (decl.Symbol.IsRef)
            {
                Report(Id2008, Msg2008, operation.Syntax);
            }
        }

        private static SyntaxNode GetDeclaratorSyntax(IVariableDeclaratorOperation decl, IVariableDeclarationOperation operation)
        {
            SyntaxNode reportNode = operation.Syntax;
            SyntaxReference? declRef = decl.Symbol == null ? null : decl.Symbol.DeclaringSyntaxReferences.FirstOrDefault();
            if (declRef == null)
            {
                return reportNode;
            }

            SyntaxNode? declNode = declRef.GetSyntax();
            if (declNode != null)
            {
                reportNode = declNode;
            }

            return reportNode;
        }

        private void CheckVirtualInvocation(IMethodSymbol method, IInvocationOperation operation)
        {
            if (method.IsVirtual || method.IsAbstract)
            {
                Report("AA2012", "Virtual, abstract, interface or delegate invocation.", operation.Syntax);
            }

            if (method.ContainingType != null && method.ContainingType.TypeKind == TypeKind.Interface)
            {
                Report("AA2012", "Virtual, abstract, interface or delegate invocation.", operation.Syntax);
            }
        }

        private void CheckExternalCall(IMethodSymbol method, IInvocationOperation operation)
        {
            bool hasSource = HasSource(method);
            bool intrinsic = IsIntrinsic(method);
            bool externSym = IsExternSymbol(method);

            if (hasSource || intrinsic || externSym)
            {
                return;
            }

            bool allowed = false;
            if (allowedExternSymbols != null)
            {
                allowed = allowedExternSymbols.Any(s => string.Equals(s, method.Name, StringComparison.Ordinal) ||
                    string.Equals(s, method.ToDisplayString(), StringComparison.Ordinal));
            }

            if (!allowed)
            {
                Report("AA2006", "Call to a method without source that is not intrinsic or extern symbol.", operation.Syntax);
            }
        }


    }
}
