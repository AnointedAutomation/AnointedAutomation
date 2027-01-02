// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The shared ownership flow engine. It runs once per method body and records owner uses and strict-mode
    /// metadata calls for the rule checkers.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {
        private static readonly ImmutableHashSet<string> OwnershipAttributeNames = ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "TransfersOwnershipAttribute",
            "ReturnsOwnershipAttribute",
            "LinearAttribute",
            "OwnedFieldAttribute",
            "ImmutableViewAttribute",
            "ThreadShareableAttribute",
            "ConcurrentInvocationAttribute");

        /// <summary>
        /// Analyzes one method body and returns the ownership flow result.
        /// </summary>
        /// <param name="operation">The method body or expression operation.</param>
        /// <param name="isStrict">True when strict mode is enabled.</param>
        /// <returns>The ownership flow result.</returns>
        internal static OwnershipFlowResult Analyze(IOperation operation, bool isStrict)
        {
            FlowContext context = new FlowContext(isStrict);
            Dictionary<ISymbol, OwnerStates> state = new Dictionary<ISymbol, OwnerStates>(SymbolEqualityComparer.Default);
            Walk(operation, state, context);
            return context.ToResult();
        }

        private static Dictionary<ISymbol, OwnerStates> Clone(Dictionary<ISymbol, OwnerStates> state)
        {
            return new Dictionary<ISymbol, OwnerStates>(state, SymbolEqualityComparer.Default);
        }

        private static bool ContainsOwnershipAttribute(ImmutableArray<AttributeData> attributes)
        {
            return attributes.Any(IsOwnershipAttribute);
        }

        private static List<KeyValuePair<IOperation, OwnerStates>> GetArgumentOwners(
            IEnumerable<IOperation> argumentValues,
            Dictionary<ISymbol, OwnerStates> state)
        {
            return argumentValues
                .Select(value => new KeyValuePair<IOperation, ISymbol?>(value, GetOwnerSymbol(value)))
                .Where(pair => pair.Value != null)
                .Select(pair => new KeyValuePair<IOperation, OwnerStates>(pair.Key, GetState(state, pair.Value!)))
                .ToList();
        }

        private static ISymbol? GetOwnerSymbol(IOperation? operation)
        {
            IOperation? current = operation;
            while (current != null)
            {
                if (current is ILocalReferenceOperation local && OwnershipSymbols.IsOwnerType(local.Local.Type))
                {
                    return local.Local;
                }

                if (current is IParameterReferenceOperation parameter && OwnershipSymbols.IsOwnerType(parameter.Parameter.Type))
                {
                    return parameter.Parameter;
                }

                if (current is IConversionOperation conversion)
                {
                    current = conversion.Operand;
                    continue;
                }

                if (current is IParenthesizedOperation parenthesized)
                {
                    current = parenthesized.Operand;
                    continue;
                }

                break;
            }

            return null;
        }

        private static OwnerStates GetState(Dictionary<ISymbol, OwnerStates> state, ISymbol symbol)
        {
            if (state.TryGetValue(symbol, out OwnerStates value))
            {
                return value;
            }

            return OwnerStates.Live;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleAssignment(
            ISimpleAssignmentOperation assignment,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(assignment.Value, state, context);
            state = Walk(assignment.Target, state, context);
            ISymbol? target = GetOwnerSymbol(assignment.Target);
            if (target != null)
            {
                state[target] = OwnerStates.Live;
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleConditional(
            IConditionalOperation conditional,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(conditional.Condition, state, context);
            Dictionary<ISymbol, OwnerStates> whenTrue = Walk(conditional.WhenTrue, Clone(state), context);
            Dictionary<ISymbol, OwnerStates> whenFalse = Clone(state);
            if (conditional.WhenFalse != null)
            {
                whenFalse = Walk(conditional.WhenFalse, Clone(state), context);
            }

            return Merge(whenTrue, whenFalse);
        }

        private static Dictionary<ISymbol, OwnerStates> HandleDeclarator(
            IVariableDeclaratorOperation declarator,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            if (declarator.Initializer != null)
            {
                state = Walk(declarator.Initializer.Value, state, context);
            }

            if (OwnershipSymbols.IsOwnerType(declarator.Symbol.Type))
            {
                state[declarator.Symbol] = OwnerStates.Live;
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleFor(
            IForLoopOperation forLoop,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            foreach (IOperation before in forLoop.Before)
            {
                state = Walk(before, state, context);
            }

            state = Walk(forLoop.Condition, state, context);
            state = WalkLoopBody(forLoop.Body, state, context);
            foreach (IOperation bottom in forLoop.AtLoopBottom)
            {
                state = Walk(bottom, state, context);
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleForEach(
            IForEachLoopOperation forEach,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(forEach.Collection, state, context);
            state = WalkLoopBody(forEach.Body, state, context);
            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleInvocation(
            IInvocationOperation invocation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            IMethodSymbol method = invocation.TargetMethod;
            bool isMove = IsMoveMethod(method);
            RecordReceiverUse(invocation, isMove, state, context);
            List<IOperation> argumentValues = invocation.Arguments
                .Select(argument => argument.Value)
                .OfType<IOperation>()
                .ToList();
            List<KeyValuePair<IOperation, OwnerStates>> ownerArguments = GetArgumentOwners(argumentValues, state);
            if (invocation.Instance != null)
            {
                state = Walk(invocation.Instance, state, context);
            }

            foreach (IOperation value in argumentValues)
            {
                state = Walk(value, state, context);
            }

            RecordArgumentUses(invocation, method, ownerArguments, context);
            ISymbol? receiver = GetOwnerSymbol(invocation.Instance);
            if (receiver != null && isMove)
            {
                state[receiver] = OwnerStates.Moved;
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleLock(
            ILockOperation lockOperation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(lockOperation.LockedValue, state, context);
            return Walk(lockOperation.Body, state, context);
        }

        private static Dictionary<ISymbol, OwnerStates> HandlePropertyReference(
            IPropertyReferenceOperation property,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            ISymbol? receiver = GetOwnerSymbol(property.Instance);
            if (receiver != null)
            {
                context.RecordUse(property, receiver, GetState(state, receiver));
            }

            if (property.Instance != null)
            {
                state = Walk(property.Instance, state, context);
            }

            foreach (IArgumentOperation argument in property.Arguments)
            {
                state = Walk(argument.Value, state, context);
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleSwitch(
            ISwitchOperation switchOperation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(switchOperation.Value, state, context);
            if (switchOperation.Cases.IsEmpty)
            {
                return state;
            }

            List<Dictionary<ISymbol, OwnerStates>> outputs = new List<Dictionary<ISymbol, OwnerStates>>();
            foreach (ISwitchCaseOperation switchCase in switchOperation.Cases)
            {
                Dictionary<ISymbol, OwnerStates> branch = Clone(state);
                foreach (IOperation clause in switchCase.Clauses)
                {
                    branch = Walk(clause, branch, context);
                }

                foreach (IOperation body in switchCase.Body)
                {
                    branch = Walk(body, branch, context);
                }

                outputs.Add(branch);
            }

            Dictionary<ISymbol, OwnerStates> merged = outputs[0];
            for (int index = 1; index < outputs.Count; index++)
            {
                merged = Merge(merged, outputs[index]);
            }

            return merged;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleTry(
            ITryOperation tryOperation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(tryOperation.Body, state, context);
            foreach (ICatchClauseOperation clause in tryOperation.Catches)
            {
                state = Walk(clause, Clone(state), context);
            }

            if (tryOperation.Finally != null)
            {
                state = Walk(tryOperation.Finally, state, context);
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> HandleUsing(
            IUsingOperation usingOperation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(usingOperation.Resources, state, context);
            return Walk(usingOperation.Body, state, context);
        }

        private static Dictionary<ISymbol, OwnerStates> HandleWhile(
            IWhileLoopOperation loop,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            state = Walk(loop.Condition, state, context);
            state = WalkLoopBody(loop.Body, state, context);
            return state;
        }

        private static bool HasMoved(OwnerStates state)
        {
            return (state & OwnerStates.Moved) == OwnerStates.Moved;
        }

        private static bool IsMetadataMethod(IMethodSymbol method)
        {
            return method.DeclaringSyntaxReferences.IsEmpty;
        }

        private static bool IsMoveMethod(IMethodSymbol method)
        {
            return string.Equals(method.Name, "Move", StringComparison.Ordinal)
                && OwnershipSymbols.IsOwnerType(method.ContainingType);
        }

        private static bool IsOwnershipAnnotated(IMethodSymbol method)
        {
            if (ContainsOwnershipAttribute(method.GetAttributes())
                || ContainsOwnershipAttribute(method.GetReturnTypeAttributes()))
            {
                return true;
            }

            if (method.Parameters.Any(parameter => ContainsOwnershipAttribute(parameter.GetAttributes())))
            {
                return true;
            }

            return method.ContainingType != null
                && ContainsOwnershipAttribute(method.ContainingType.GetAttributes());
        }

        private static bool IsOwnershipAttribute(AttributeData attribute)
        {
            INamedTypeSymbol? attributeType = attribute.AttributeClass;
            if (attributeType == null)
            {
                return false;
            }

            if (!string.Equals(attributeType.ContainingNamespace.ToDisplayString(), "AnointedAutomation.Ownership", StringComparison.Ordinal))
            {
                return false;
            }

            return OwnershipAttributeNames.Contains(attributeType.Name);
        }

        private static Dictionary<ISymbol, OwnerStates> Merge(
            Dictionary<ISymbol, OwnerStates> left,
            Dictionary<ISymbol, OwnerStates> right)
        {
            Dictionary<ISymbol, OwnerStates> merged = Clone(left);
            foreach (KeyValuePair<ISymbol, OwnerStates> pair in right)
            {
                if (merged.TryGetValue(pair.Key, out OwnerStates existing))
                {
                    merged[pair.Key] = existing | pair.Value;
                }
                else
                {
                    merged[pair.Key] = pair.Value;
                }
            }

            return merged;
        }

        private static void RecordArgumentUses(
            IInvocationOperation invocation,
            IMethodSymbol method,
            List<KeyValuePair<IOperation, OwnerStates>> ownerArguments,
            FlowContext context)
        {
            bool metadataEscape = context.IsStrict && IsMetadataMethod(method) && !IsOwnershipAnnotated(method);
            foreach (KeyValuePair<IOperation, OwnerStates> argument in ownerArguments)
            {
                ISymbol? owner = GetOwnerSymbol(argument.Key);
                if (owner == null)
                {
                    continue;
                }

                context.RecordUse(argument.Key, owner, argument.Value);
                if (metadataEscape)
                {
                    context.RecordMetadataCall(invocation, method, argument.Key);
                }
            }
        }

        private static void RecordReceiverUse(
            IInvocationOperation invocation,
            bool isMove,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            ISymbol? receiver = GetOwnerSymbol(invocation.Instance);
            if (receiver == null)
            {
                return;
            }

            OwnerStates receiverState = GetState(state, receiver);
            if (!isMove || HasMoved(receiverState))
            {
                context.RecordUse(invocation, receiver, receiverState);
            }
        }

        private static Dictionary<ISymbol, OwnerStates>? TryWalkBranching(
            IOperation operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            switch (operation)
            {
                case IConditionalOperation conditional:
                    return HandleConditional(conditional, state, context);
                case IWhileLoopOperation loop:
                    return HandleWhile(loop, state, context);
                case IForLoopOperation forLoop:
                    return HandleFor(forLoop, state, context);
                case IForEachLoopOperation forEach:
                    return HandleForEach(forEach, state, context);
                case ISwitchOperation switchOperation:
                    return HandleSwitch(switchOperation, state, context);
                case ITryOperation tryOperation:
                    return HandleTry(tryOperation, state, context);
                case IUsingOperation usingOperation:
                    return HandleUsing(usingOperation, state, context);
                case ILockOperation lockOperation:
                    return HandleLock(lockOperation, state, context);
                default:
                    return null;
            }
        }

        private static Dictionary<ISymbol, OwnerStates>? TryWalkSequence(
            IOperation operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            switch (operation)
            {
                case IBlockOperation block:
                    return WalkBlock(block, state, context);
                case IExpressionStatementOperation statement:
                    return Walk(statement.Operation, state, context);
                case IVariableDeclaratorOperation declarator:
                    return HandleDeclarator(declarator, state, context);
                case ISimpleAssignmentOperation assignment:
                    return HandleAssignment(assignment, state, context);
                case IReturnOperation returnOperation:
                    return Walk(returnOperation.ReturnedValue, state, context);
                case IThrowOperation throwOperation:
                    return Walk(throwOperation.Exception, state, context);
                default:
                    return null;
            }
        }

        private static Dictionary<ISymbol, OwnerStates> Walk(
            IOperation? operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            if (operation == null)
            {
                return state;
            }

            Dictionary<ISymbol, OwnerStates>? sequence = TryWalkSequence(operation, state, context);
            if (sequence != null)
            {
                return sequence;
            }

            Dictionary<ISymbol, OwnerStates>? branching = TryWalkBranching(operation, state, context);
            if (branching != null)
            {
                return branching;
            }

            return WalkExpression(operation, state, context);
        }

        private static Dictionary<ISymbol, OwnerStates> WalkBlock(
            IBlockOperation block,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            foreach (IOperation child in block.Operations)
            {
                state = Walk(child, state, context);
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> WalkChildren(
            IOperation operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            foreach (IOperation child in operation.ChildOperations)
            {
                state = Walk(child, state, context);
            }

            return state;
        }

        private static Dictionary<ISymbol, OwnerStates> WalkExpression(
            IOperation operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            switch (operation)
            {
                case IInvocationOperation invocation:
                    return HandleInvocation(invocation, state, context);
                case IPropertyReferenceOperation property:
                    return HandlePropertyReference(property, state, context);
                case IConversionOperation conversion:
                    return Walk(conversion.Operand, state, context);
                case IParenthesizedOperation parenthesized:
                    return Walk(parenthesized.Operand, state, context);
                default:
                    return WalkChildren(operation, state, context);
            }
        }

        private static Dictionary<ISymbol, OwnerStates> WalkLoopBody(
            IOperation? body,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            Dictionary<ISymbol, OwnerStates> entry = Clone(state);
            Dictionary<ISymbol, OwnerStates> afterFirstPass = Walk(body, Clone(entry), context);
            Dictionary<ISymbol, OwnerStates> afterSecondPass = Walk(body, Clone(afterFirstPass), context);
            return Merge(entry, Merge(afterFirstPass, afterSecondPass));
        }

        private sealed class FlowContext
        {
            private readonly Dictionary<IOperation, MetadataCallSite> metadataCalls = new Dictionary<IOperation, MetadataCallSite>();
            private readonly Dictionary<IOperation, OwnerUseSite> uses = new Dictionary<IOperation, OwnerUseSite>();

            internal FlowContext(bool isStrict)
            {
                IsStrict = isStrict;
            }

            internal bool IsStrict { get; }

            internal void RecordMetadataCall(IOperation operation, IMethodSymbol method, IOperation ownerArgument)
            {
                if (!metadataCalls.ContainsKey(operation))
                {
                    metadataCalls.Add(operation, new MetadataCallSite(operation, method, ownerArgument));
                }
            }

            internal void RecordUse(IOperation operation, ISymbol owner, OwnerStates stateBefore)
            {
                if (!uses.ContainsKey(operation))
                {
                    uses.Add(operation, new OwnerUseSite(operation, owner, stateBefore));
                }
            }

            internal OwnershipFlowResult ToResult()
            {
                return new OwnershipFlowResult(
                    uses.Values.ToImmutableArray(),
                    metadataCalls.Values.ToImmutableArray(),
                    IsStrict);
            }
        }
    }
}
