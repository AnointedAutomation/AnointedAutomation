// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Ownership;

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// The freestanding validator.
    /// </summary>
    public static class FreestandingValidator
    {
        /// <summary>
        /// Validates a compilation and returns diagnostics and reachable methods.
        /// </summary>
        /// <param name="compilation">The compilation to validate.</param>
        /// <param name="allowedExternSymbols">Allowlisted extern symbol names.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The validation result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when compilation or allowedExternSymbols is null.</exception>
        public static FreestandingValidationResult Validate(CSharpCompilation compilation, IReadOnlyCollection<string> allowedExternSymbols, CancellationToken cancellationToken)
        {
            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            if (allowedExternSymbols == null)
            {
                throw new ArgumentNullException(nameof(allowedExternSymbols));
            }

            cancellationToken.ThrowIfCancellationRequested();

            List<FreestandingDiagnostic> diagnostics = new List<FreestandingDiagnostic>();
            HashSet<IMethodSymbol> reachable = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);

            // Find entry points
            List<IMethodSymbol> entryPoints = FindEntryPoints(compilation, cancellationToken);

            // AA2011 count
            if (entryPoints.Count == 0 || entryPoints.Count > 1)
            {
                ReportZeroOrMoreEntryPoints(diagnostics, compilation);
            }

            // validate entry point signature
            ValidateEntryPointSignatures(entryPoints, diagnostics);

            // Reachability from entry points
            Queue<IMethodSymbol> queue = new Queue<IMethodSymbol>();

            foreach (IMethodSymbol ep in entryPoints)
            {
                queue.Enqueue(ep);
            }

            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IMethodSymbol current = queue.Dequeue();
                ProcessReachableMethod(current, compilation, allowedExternSymbols, diagnostics, cancellationToken, reachable, queue);
            }

            // AA2013: static constructors and static field initializers
            CheckStaticConstructorsAndFields(compilation, diagnostics, cancellationToken);

            // AA2010 ownership
            AddOwnershipDiagnostics(diagnostics, compilation, cancellationToken);

            return new FreestandingValidationResult(
                diagnostics.ToImmutableArray(),
                reachable.ToList());
        }

        private static List<IMethodSymbol> FindEntryPoints(CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            List<IMethodSymbol> entryPoints = new List<IMethodSymbol>();

            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                foreach (MethodDeclarationSyntax md in tree.GetRoot(cancellationToken).DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (!HasEntryPointAttribute(md))
                    {
                        continue;
                    }

                    SemanticModel m = compilation.GetSemanticModel(tree);
                    IMethodSymbol? sym = m.GetDeclaredSymbol(md, cancellationToken);
                    if (sym != null)
                    {
                        entryPoints.Add(sym);
                    }
                }
            }

            return entryPoints;
        }

        private static bool HasEntryPointAttribute(MethodDeclarationSyntax md)
        {
            return md.AttributeLists.Any(attrList => attrList.Attributes.Any(a => string.Equals(a.Name.ToString(), "EntryPoint", StringComparison.Ordinal) ||
                a.Name.ToString().Contains("EntryPoint")));
        }

        private static void ReportZeroOrMoreEntryPoints(List<FreestandingDiagnostic> diagnostics, CSharpCompilation compilation)
        {
            SyntaxTree? firstTree = compilation.SyntaxTrees.FirstOrDefault();
            if (firstTree == null)
            {
                return;
            }

            SyntaxNode node = firstTree.GetRoot();
            Location loc = node.GetLocation();
            FileLinePositionSpan span = loc.GetLineSpan();
            diagnostics.Add(new FreestandingDiagnostic(
                "AA2011",
                "Zero or more than one EntryPoint.",
                span.Path,
                span.StartLinePosition.Line + 1,
                span.StartLinePosition.Character + 1));
        }

        private static void ValidateEntryPointSignatures(List<IMethodSymbol> entryPoints, List<FreestandingDiagnostic> diagnostics)
        {
            foreach (IMethodSymbol ep in entryPoints)
            {
                ValidateOneEntryPoint(ep, diagnostics);
            }
        }

        private static void ValidateOneEntryPoint(IMethodSymbol ep, List<FreestandingDiagnostic> diagnostics)
        {
            bool valid = ep.IsStatic && ep.ReturnsVoid && ep.Parameters.Length == 2;
            if (valid)
            {
                valid = ep.Parameters[0].Type.SpecialType == SpecialType.System_UInt32 &&
                        ep.Parameters[1].Type.SpecialType == SpecialType.System_UInt64;
            }

            if (!valid)
            {
                ReportSymbol(diagnostics, ep, "AA2011", "Entry point signature must be static void (uint, ulong).", CancellationToken.None);
            }
        }

        private static void ProcessReachableMethod(IMethodSymbol current, CSharpCompilation compilation, IReadOnlyCollection<string> allowedExternSymbols, List<FreestandingDiagnostic> diagnostics, CancellationToken cancellationToken, HashSet<IMethodSymbol> reachable, Queue<IMethodSymbol> queue)
        {
            if (current == null)
            {
                return;
            }

            if (reachable.Contains(current))
            {
                return;
            }

            reachable.Add(current);

            // skip intrinsic bodies
            if (IsIntrinsic(current))
            {
                return;
            }

            if (!current.DeclaringSyntaxReferences.Any())
            {
                return;
            }

            // get body operation
            SyntaxNode node = current.DeclaringSyntaxReferences.First().GetSyntax(cancellationToken);
            MethodDeclarationSyntax? md = node as MethodDeclarationSyntax;
            if (md == null)
            {
                return;
            }

            SemanticModel sm = compilation.GetSemanticModel(md.SyntaxTree);
            IOperation? bodyOp = null;
            if (md.Body != null)
            {
                bodyOp = sm.GetOperation(md.Body, cancellationToken);
            }
            else if (md.ExpressionBody != null)
            {
                bodyOp = sm.GetOperation(md.ExpressionBody, cancellationToken);
            }

            if (bodyOp == null)
            {
                return;
            }

            // walk to find callees
            CollectCallees(bodyOp, queue, reachable);

            // validate this method
            ValidateMethod(current, md, sm, allowedExternSymbols, diagnostics, cancellationToken);
        }

        private static void CheckStaticConstructorsAndFields(CSharpCompilation compilation, List<FreestandingDiagnostic> diagnostics, CancellationToken cancellationToken)
        {
            foreach (INamedTypeSymbol type in GetAllTypes(compilation, cancellationToken))
            {
                CheckTypeStaticMembers(type, diagnostics, cancellationToken);
            }
        }

        private static void CheckTypeStaticMembers(INamedTypeSymbol type, List<FreestandingDiagnostic> diagnostics, CancellationToken cancellationToken)
        {
            foreach (IMethodSymbol ctor in type.GetMembers().OfType<IMethodSymbol>())
            {
                if (ctor.MethodKind == MethodKind.StaticConstructor)
                {
                    ReportSymbol(diagnostics, ctor, "AA2013", "Static constructor is not supported.", cancellationToken);
                }
            }

            foreach (IFieldSymbol field in type.GetMembers().OfType<IFieldSymbol>())
            {
                CheckStaticField(field, diagnostics, cancellationToken);
            }
        }

        private static void CheckStaticField(IFieldSymbol field, List<FreestandingDiagnostic> diagnostics, CancellationToken cancellationToken)
        {
            if (!field.IsStatic || field.HasConstantValue)
            {
                return;
            }

            SyntaxReference? fsr = field.DeclaringSyntaxReferences.FirstOrDefault();
            if (fsr == null)
            {
                return;
            }

            SyntaxNode fnode = fsr.GetSyntax(cancellationToken);
            if (fnode is VariableDeclaratorSyntax vd && vd.Initializer != null)
            {
                ReportSymbol(diagnostics, field, "AA2013", "Static field initializer must be a constant.", cancellationToken);
            }
        }

        private static void AddOwnershipDiagnostics(List<FreestandingDiagnostic> diagnostics, CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            IReadOnlyList<OwnershipDiagnostic> ownership = OwnershipValidation.Validate(compilation, cancellationToken);
            foreach (OwnershipDiagnostic od in ownership)
            {
                string msg = od.Message;
                if (!msg.Contains("WasSuppressed"))
                {
                    msg += " WasSuppressed";
                }

                diagnostics.Add(new FreestandingDiagnostic(
                    "AA2010",
                    msg,
                    od.FilePath,
                    od.Line,
                    od.Column));
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetAllTypes(CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                SemanticModel sm = compilation.GetSemanticModel(tree);
                foreach (ClassDeclarationSyntax cds in tree.GetRoot(cancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    INamedTypeSymbol? sym = sm.GetDeclaredSymbol(cds, cancellationToken);
                    if (sym != null)
                    {
                        yield return sym;
                    }
                }

                foreach (StructDeclarationSyntax sds in tree.GetRoot(cancellationToken).DescendantNodes().OfType<StructDeclarationSyntax>())
                {
                    INamedTypeSymbol? sym = sm.GetDeclaredSymbol(sds, cancellationToken);
                    if (sym != null)
                    {
                        yield return sym;
                    }
                }
            }
        }

        private static void ValidateMethod(IMethodSymbol method, MethodDeclarationSyntax md, SemanticModel sm, IReadOnlyCollection<string> allowedExternSymbols, List<FreestandingDiagnostic> diagnostics, CancellationToken cancellationToken)
        {
            // AA2009 parameter count
            CheckParameterCount(method, md, diagnostics);

            // AA2007 type checks
            CheckMethodTypes(method, md, diagnostics);

            // async and ref return
            CheckMethodModifiers(method, md, diagnostics);

            // walk body
            IOperation? bodyOp = null;
            if (md.Body != null)
            {
                bodyOp = sm.GetOperation(md.Body, cancellationToken);
            }
            else if (md.ExpressionBody != null)
            {
                bodyOp = sm.GetOperation(md.ExpressionBody, cancellationToken);
            }

            if (bodyOp != null)
            {
                SubsetWalker walker = new SubsetWalker(diagnostics, allowedExternSymbols);
                walker.Visit(bodyOp);
            }
        }

        private static void CheckParameterCount(IMethodSymbol method, MethodDeclarationSyntax md, List<FreestandingDiagnostic> diagnostics)
        {
            int paramCount = method.Parameters.Length;
            if (!method.IsStatic)
            {
                paramCount += 1;
            }

            if (paramCount > 6)
            {
                ReportSyntax(diagnostics, md.Identifier, "AA2009", "More than 6 parameters.");
            }
        }

        private static void CheckMethodTypes(IMethodSymbol method, MethodDeclarationSyntax md, List<FreestandingDiagnostic> diagnostics)
        {
            if (!method.ReturnsVoid && !IsSupportedType(method.ReturnType))
            {
                ReportSyntax(diagnostics, md.Identifier, "AA2007", "Unsupported type.");
            }

            if (method.Parameters.Any(p => !IsSupportedType(p.Type)))
            {
                ReportSyntax(diagnostics, md.Identifier, "AA2007", "Unsupported type.");
            }
        }

        private static void CheckMethodModifiers(IMethodSymbol method, MethodDeclarationSyntax md, List<FreestandingDiagnostic> diagnostics)
        {
            if (method.IsAsync)
            {
                ReportSyntax(diagnostics, md.Identifier, "AA2008", "Unsupported statement or expression.");
            }

            if (method.RefKind != RefKind.None)
            {
                ReportSyntax(diagnostics, md.Identifier, "AA2008", "Unsupported statement or expression.");
            }
        }

        private static bool IsIntrinsic(IMethodSymbol method)
        {
            if (method == null)
            {
                return false;
            }

            if (method.GetAttributes().Any(ad => ad.AttributeClass != null && string.Equals(ad.AttributeClass.Name, "IntrinsicAttribute", StringComparison.Ordinal)))
            {
                return true;
            }

            return false;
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

        private static void CollectCallees(IOperation op, Queue<IMethodSymbol> queue, HashSet<IMethodSymbol> reachable)
        {
            foreach (IOperation child in op.Descendants())
            {
                EnqueueInvocation(child, queue, reachable);
                EnqueueObjectCreation(child, queue, reachable);
                EnqueuePropertyAccessors(child, queue, reachable);
            }
        }

        private static void EnqueueInvocation(IOperation child, Queue<IMethodSymbol> queue, HashSet<IMethodSymbol> reachable)
        {
            if (child is not IInvocationOperation inv)
            {
                return;
            }

            IMethodSymbol m = inv.TargetMethod;
            if (m != null && !reachable.Contains(m))
            {
                queue.Enqueue(m);
            }
        }

        private static void EnqueueObjectCreation(IOperation child, Queue<IMethodSymbol> queue, HashSet<IMethodSymbol> reachable)
        {
            if (child is not IObjectCreationOperation oc)
            {
                return;
            }

            IMethodSymbol? ctor = oc.Constructor;
            if (ctor != null && !reachable.Contains(ctor))
            {
                queue.Enqueue(ctor);
            }
        }

        private static void EnqueuePropertyAccessors(IOperation child, Queue<IMethodSymbol> queue, HashSet<IMethodSymbol> reachable)
        {
            if (child is not IPropertyReferenceOperation pr)
            {
                return;
            }

            if (pr.Property.GetMethod != null && !reachable.Contains(pr.Property.GetMethod))
            {
                queue.Enqueue(pr.Property.GetMethod);
            }

            if (pr.Property.SetMethod != null && !reachable.Contains(pr.Property.SetMethod))
            {
                queue.Enqueue(pr.Property.SetMethod);
            }
        }

        private static void ReportSymbol(List<FreestandingDiagnostic> diagnostics, ISymbol symbol, string id, string message, CancellationToken cancellationToken)
        {
            SyntaxReference? sr = symbol.DeclaringSyntaxReferences.FirstOrDefault();
            if (sr == null)
            {
                return;
            }

            SyntaxNode node = sr.GetSyntax(cancellationToken);
            Location loc = node.GetLocation();
            FileLinePositionSpan span = loc.GetLineSpan();
            diagnostics.Add(new FreestandingDiagnostic(
                id,
                message,
                span.Path,
                span.StartLinePosition.Line + 1,
                span.StartLinePosition.Character + 1));
        }

        private static void ReportSyntax(List<FreestandingDiagnostic> diagnostics, SyntaxToken token, string id, string message)
        {
            Location loc = token.GetLocation();
            FileLinePositionSpan span = loc.GetLineSpan();
            diagnostics.Add(new FreestandingDiagnostic(
                id,
                message,
                span.Path,
                span.StartLinePosition.Line + 1,
                span.StartLinePosition.Character + 1));
        }
    }
}
