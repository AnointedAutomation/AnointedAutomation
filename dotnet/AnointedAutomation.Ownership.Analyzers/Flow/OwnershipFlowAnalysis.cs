// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers.Flow;

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Shared flow engine that analyzes ownership flow through a method body once per method.
/// </summary>
internal static class OwnershipFlowAnalysis
{
    /// <summary>
    /// Analyzes the ownership flow through a method body.
    /// </summary>
    /// <param name="method">The method to analyze.</param>
    /// <param name="semanticModel">The semantic model for the method.</param>
    /// <returns>The ownership flow result.</returns>
    public static OwnershipFlowResult AnalyzeMethod(IMethodSymbol method, SemanticModel semanticModel)
    {
        var result = new OwnershipFlowResult();

        // Collect all symbols that represent owned resources (Owner<T> instances)
        var ownedSymbols = CollectOwnedSymbols(method, semanticModel);

        // Track state for each owned symbol through the method body
        var stateMap = new Dictionary<string, OwnershipState>();
        foreach (var sym in ownedSymbols)
            stateMap[sym.Name] = OwnershipState.Live;

        // Data-flow analysis through the method body
        AnalyzeMethodBody(method.Body, stateMap, semanticModel);

        // Determine final state
        bool hasReleased = stateMap.Values.Any(v => v == OwnershipState.Released);
        bool hasMoved = stateMap.Values.Any(v => v == OwnershipState.Moved);

        // State precedence: Released takes over, then Moved, then Live
        if (hasReleased)
            result.State = OwnershipState.Released;
        else if (hasMoved)
            result.State = OwnershipState.Moved;
        else
            result.State = OwnershipState.Live;

        result.WasExplicitlyMoved = HasExplicitMoveReturn(method, semanticModel);

        return result;
    }

    private static bool HasExplicitMoveReturn(IMethodSymbol method, SemanticModel semanticModel)
    {
        // Check if method has [ReturnsOwnership] attribute and returns a value
        var returnsOwnershipAttr = method.GetAttributeReturnsOwnership();
        if (returnsOwnershipAttr == null) return false;

        // Check return statements - if any return x from a ReturnsOwnership method, it's a move
        if (method.Body != null)
        {
            foreach (var stmt in method.Body.Statements)
            {
                if (stmt is ReturnStatementSyntax rs && rs.Expression != null)
                {
                    // Return from [ReturnsOwnership] method transfers ownership (Moved)
                    return true;
                }
            }
        }
        return false;
    }

    private static IEnumerable<ISymbol> CollectOwnedSymbols(IMethodSymbol method, SemanticModel semanticModel)
    {
        var symbols = new List<ISymbol>();

        // Collect parameters marked with [TransfersOwnership]
        foreach (var param in method.Parameters)
        {
            var attr = param.GetAttributeTransfersOwnership();
            if (attr != null)
                symbols.Add(param);
        }

        // Collect local variables that are Owner<T> instances
        if (method.Body != null)
        {
            foreach (var stmt in method.Body.Statements)
            {
                CollectSymbolsFromStatement(stmt, symbols, semanticModel);
            }
        }

        return symbols;
    }

    private static void CollectSymbolsFromStatement(
        StatementSyntax stmt,
        List<ISymbol> symbols,
        SemanticModel semanticModel)
    {
        if (stmt is LocalDeclarationStatementSyntax localDecl)
        {
            foreach (var variable in localDecl.Variables)
            {
                var sym = semanticModel.GetSymbolInfo(variable).Symbol;
                if (sym != null && (sym is IParameterSymbol || sym is ILocalVariableSymbol))
                {
                    // Check if the type is Owner<T>
                    var type = semanticModel.GetTypeInfo(variable).ConvertedType ?? variable.Type;
                    if (TypeIsOwnerType(type))
                        symbols.Add(sym);
                }
            }
        }
        else if (stmt is ExpressionStatementSyntax exprStmt && exprStmt.Expression is InvocationExpressionSyntax invocation)
        {
            // Check for Owner.Dispose() calls - mark the receiver as owned
            if (TryGetOwnerReceiver(invocation, out var ownerRef))
            {
                // Only add if not already in the map
                if (!stateMap.ContainsKey(ownerRef))
                    stateMap[ownerRef] = OwnershipState.Live;
            }
        }
    }

    private static bool TypeIsOwnerType(ITypeSymbol type)
        => type.ToString() == "AnointedAutomation.Ownership.Owner`1"
           || type.ToString().StartsWith("AnointedAutomation.Ownership.Owner`1[");

    private static bool TryGetOwnerReceiver(InvocationExpressionSyntax invocation, out string ownerRef)
    {
        ownerRef = string.Empty;

        // Check if this is a Dispose() call
        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess &&
            memberAccess.Name.Identifier.Text == "Dispose")
        {
            // The receiver of Dispose() is the owned resource
            if (memberAccess.Expression is IdentifierNameSyntax identifier)
            {
                ownerRef = identifier.Identifier.Text;
                return true;
            }
        }

        return false;
    }

    private static void AnalyzeMethodBody(
        BlockSyntax? block,
        Dictionary<string, OwnershipState> stateMap,
        SemanticModel semanticModel)
    {
        if (block == null) return;

        foreach (var stmt in block.Statements)
        {
            AnalyzeStatement(stmt, stateMap, semanticModel);
        }
    }

    private static void AnalyzeStatement(
        StatementSyntax stmt,
        Dictionary<string, OwnershipState> stateMap,
        SemanticModel semanticModel)
    {
        if (stmt is LocalDeclarationStatementSyntax localDecl)
        {
            ProcessLocalDeclaration(localDecl, stateMap, semanticModel);
        }
        else if (stmt is ExpressionStatementSyntax exprStmt)
        {
            AnalyzeExpressionStatement(exprStmt, stateMap, semanticModel);
        }
        else if (stmt is ReturnStatementSyntax returnStmt)
        {
            ProcessReturnStatement(returnStmt, stateMap, semanticModel);
        }
        else if (stmt is IfStatementSyntax ifStmt)
        {
            AnalyzeStatement(ifStmt.Statement, stateMap, semanticModel);
            if (ifStmt.Else is { } elseStmt)
                AnalyzeStatement(elseStmt, stateMap, semanticModel);
        }
        else if (stmt is SwitchStatementSyntax switchStmt)
        {
            foreach (var section in switchStmt.Sections)
                AnalyzeStatement(section.Statement, stateMap, semanticModel);
        }
        else if (stmt is TryStatementSyntax tryStmt)
        {
            AnalyzeStatement(tryStmt.Block, stateMap, semanticModel);
            if (tryStmt.Catch is { } catchStmt)
                AnalyzeStatement(catchStmt.Block, stateMap, semanticModel);
            if (tryStmt.Finally is { } finallyStmt)
                AnalyzeStatement(finallyStmt.Block, stateMap, semanticModel);
        }
    }

    private static void ProcessLocalDeclaration(
        LocalDeclarationStatementSyntax localDecl,
        Dictionary<string, OwnershipState> stateMap,
        SemanticModel semanticModel)
    {
        foreach (var variable in localDecl.Variables)
        {
            var sym = semanticModel.GetSymbolInfo(variable).Symbol;
            if (sym != null && (sym is IParameterSymbol || sym is ILocalVariableSymbol))
            {
                var name = sym.Name;
                // New local starts as Live
                stateMap[name] = OwnershipState.Live;
            }
        }
    }

    private static void AnalyzeExpressionStatement(
        ExpressionStatementSyntax exprStmt,
        Dictionary<string, OwnershipState> stateMap,
        SemanticModel semanticModel)
    {
        var expr = exprStmt.Expression;

        // Handle Dispose() calls: mark receiver as Released
        if (expr is InvocationExpressionSyntax invocation &&
            invocation.Expression is MemberAccessExpressionSyntax memberAccess &&
            memberAccess.Name.Identifier.Text == "Dispose")
        {
            if (TryGetOwnerReceiver(invocation, out var ownerRef) &&
                stateMap.TryGetValue(ownerRef, out var currentState))
            {
                // After dispose, resource is Released
                stateMap[ownerRef] = OwnershipState.Released;
            }
        }

        // Handle Move() calls: transfer ownership - source becomes Moved
        if (expr is InvocationExpressionSyntax moveInv &&
            moveInv.Expression is MemberAccessExpressionSyntax moveMember &&
            moveMember.Name.Identifier.Text == "Move")
        {
            if (TryGetOwnerReceiver(moveInv, out var ownerRef) &&
                stateMap.TryGetValue(ownerRef, out var currentState))
            {
                // Source becomes Moved (ownership transferred)
                stateMap[ownerRef] = OwnershipState.Moved;
            }
        }

        // Handle using declarations: resource disposed at end of scope
        if (expr is UsingDeclarationSyntax usingDecl)
        {
            var varSym = usingDecl.Variable?.Symbol;
            if (varSym != null)
            {
                var name = varSym.Name;
                stateMap[name] = OwnershipState.Released;
            }
        }
    }

    private static void ProcessReturnStatement(
        ReturnStatementSyntax returnStmt,
        Dictionary<string, OwnershipState> stateMap,
        SemanticModel semanticModel)
    {
        if (returnStmt.Expression is { } expr)
        {
            // If returning from a [ReturnsOwnership] method, mark as Moved (ownership transferred to caller)
            var method = returnStmt.Ancestors.OfType<IMethodSymbol>().FirstOrDefault();
            if (method != null)
            {
                var returnsOwnershipAttr = method.GetAttributeReturnsOwnership();
                if (returnsOwnershipAttr != null)
                {
                    // Find the symbol being returned and mark it as Moved
                    if (expr is IdentifierNameSyntax id &&
                        stateMap.TryGetValue(id.Identifier.Text, out var state))
                    {
                        stateMap[id.Identifier.Text] = OwnershipState.Moved;
                    }
                    else if (expr is MemberAccessExpressionSyntax member &&
                        stateMap.TryGetValue(member.ToString(), out state))
                    {
                        stateMap[member.ToString()] = OwnershipState.Moved;
                    }
                }
            }
        }
    }
}