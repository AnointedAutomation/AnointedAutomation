// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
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

        private static Dictionary<ISymbol, OwnerStates> Walk(
            IOperation? operation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            if (operation == null)
            {
                return state;
            }

            switch (operation)
            {
                case IBlockOperation block:
                    foreach (IOperation child in block.Operations)
                    {
                        state = Walk(child, state, context);
                    }

                    return state;

                case IExpressionStatementOperation statement:
                    return Walk(statement.Operation, state, context);

                case IVariableDeclaratorOperation declarator:
                    return HandleDeclarator(declarator, state, context);

                case ISimpleAssignmentOperation assignment:
                    return HandleAssignment(assignment, state, context);

                case IConditionalOperation conditional:
                    state = Walk(conditional.Condition, state, context);
                    Dictionary<ISymbol, OwnerStates> whenTrue = Walk(conditional.WhenTrue, Clone(state), context);
                    Dictionary<ISymbol, OwnerStates> whenFalse = conditional.WhenFalse == null
                        ? Clone(state)
                        : Walk(conditional.WhenFalse, Clone(state), context);
                    return Merge(whenTrue, whenFalse);

                case IWhileLoopOperation loop:
                    state = Walk(loop.Condition, state, context);
                    state = WalkLoopBody(loop.Body, state, context);
                    return state;

                case IForLoopOperation forLoop:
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

                case IForEachLoopOperation forEach:
                    state = Walk(forEach.Collection, state, context);
                    state = WalkLoopBody(forEach.Body, state, context);
                    return state;

                case ISwitchOperation switchOperation:
                    return HandleSwitch(switchOperation, state, context);

                case ITryOperation tryOperation:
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

                case IUsingOperation usingOperation:
                    state = Walk(usingOperation.Resources, state, context);
                    return Walk(usingOperation.Body, state, context);

                case ILockOperation lockOperation:
                    state = Walk(lockOperation.LockedValue, state, context);
                    return Walk(lockOperation.Body, state, context);

                case IReturnOperation returnOperation:
                    return Walk(returnOperation.ReturnedValue, state, context);

                case IThrowOperation throwOperation:
                    return Walk(throwOperation.Exception, state, context);

                case IInvocationOperation invocation:
                    return HandleInvocation(invocation, state, context);

                case IPropertyReferenceOperation property:
                    return HandlePropertyReference(property, state, context);

                case IConversionOperation conversion:
                    return Walk(conversion.Operand, state, context);

                case IParenthesizedOperation parenthesized:
                    return Walk(parenthesized.Operand, state, context);

                default:
                    foreach (IOperation child in operation.ChildOperations)
                    {
                        state = Walk(child, state, context);
                    }

                    return state;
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

        private static Dictionary<ISymbol, OwnerStates> HandleInvocation(
            IInvocationOperation invocation,
            Dictionary<ISymbol, OwnerStates> state,
            FlowContext context)
        {
            IMethodSymbol method = invocation.TargetMethod;
            bool isMove = IsMoveMethod(method);
            ISymbol? receiver = GetOwnerSymbol(invocation.Instance);
            if (receiver != null)
            {
                OwnerStates receiverState = GetState(state, receiver);
                if (!isMove || HasMoved(receiverState))
                {
                    context.RecordUse(invocation, receiver, receiverState);
                }
            }

            List<KeyValuePair<ISymbol, OwnerStates>> argumentOwners = new List<KeyValuePair<ISymbol, OwnerStates>>();
            List<IOperation> argumentValues = new List<IOperation>();
            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                if (argument.Value == null)
                {
                    continue;
                }

                ISymbol? owner = GetOwnerSymbol(argument.Value);
                if (owner != null)
                {
                    argumentOwners.Add(new KeyValuePair<ISymbol, OwnerStates>(owner, GetState(state, owner)));
                    argumentValues.Add(argument.Value);
                }
            }

            if (invocation.Instance != null)
            {
                state = Walk(invocation.Instance, state, context);
            }

            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                if (argument.Value != null)
                {
                    state = Walk(argument.Value, state, context);
                }
            }

            for (int index = 0; index < argumentOwners.Count; index++)
            {
                ISymbol owner = argumentOwners[index].Key;
                OwnerStates before = argumentOwners[index].Value;
                context.RecordUse(argumentValues[index], owner, before);
                if (context.IsStrict
                    && IsMetadataMethod(method)
                    && !IsOwnershipAnnotated(method))
                {
                    context.RecordMetadataCall(invocation, method, argumentValues[index]);
                }
            }

            if (receiver != null && isMove)
            {
                state[receiver] = OwnerStates.Moved;
            }

            return state;
        }

        private static bool IsMoveMethod(IMethodSymbol method)
        {
            return string.Equals(method.Name, "Move", StringComparison.Ordinal)
                && OwnershipSymbols.IsOwnerType(method.ContainingType);
        }

        private static bool IsMetadataMethod(IMethodSymbol method)
        {
            return method.DeclaringSyntaxReferences.IsEmpty;
        }

        private static bool IsOwnershipAnnotated(IMethodSymbol method)
        {
            if (ContainsOwnershipAttribute(method.GetAttributes()))
            {
                return true;
            }

            if (ContainsOwnershipAttribute(method.GetReturnTypeAttributes()))
            {
                return true;
            }

            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (ContainsOwnershipAttribute(parameter.GetAttributes()))
                {
                    return true;
                }
            }

            if (method.ContainingType != null && ContainsOwnershipAttribute(method.ContainingType.GetAttributes()))
            {
                return true;
            }

            return false;
        }

        private static bool ContainsOwnershipAttribute(ImmutableArray<AttributeData> attributes)
        {
            foreach (AttributeData attribute in attributes)
            {
                INamedTypeSymbol? attributeType = attribute.AttributeClass;
                if (attributeType == null)
                {
                    continue;
                }

                if (!string.Equals(attributeType.ContainingNamespace.ToDisplayString(), "AnointedAutomation.Ownership", StringComparison.Ordinal))
                {
                    continue;
                }

                string name = attributeType.Name;
                if (string.Equals(name, "TransfersOwnershipAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "ReturnsOwnershipAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "LinearAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "OwnedFieldAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "ImmutableViewAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "ThreadShareableAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "ConcurrentInvocationAttribute", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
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

        private static bool HasMoved(OwnerStates state)
        {
            return (state & OwnerStates.Moved) == OwnerStates.Moved;
        }

        private static Dictionary<ISymbol, OwnerStates> Clone(Dictionary<ISymbol, OwnerStates> state)
        {
            return new Dictionary<ISymbol, OwnerStates>(state, SymbolEqualityComparer.Default);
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

        private sealed class FlowContext
        {
            private readonly Dictionary<IOperation, OwnerUseSite> uses = new Dictionary<IOperation, OwnerUseSite>();
            private readonly Dictionary<IOperation, MetadataCallSite> metadataCalls = new Dictionary<IOperation, MetadataCallSite>();

            internal FlowContext(bool isStrict)
            {
                IsStrict = isStrict;
            }

            internal bool IsStrict { get; }

            internal void RecordUse(IOperation operation, ISymbol owner, OwnerStates stateBefore)
            {
                if (!uses.ContainsKey(operation))
                {
                    uses.Add(operation, new OwnerUseSite(operation, owner, stateBefore));
                }
            }

            internal void RecordMetadataCall(IOperation operation, IMethodSymbol method, IOperation ownerArgument)
            {
                if (!metadataCalls.ContainsKey(operation))
                {
                    metadataCalls.Add(operation, new MetadataCallSite(operation, method, ownerArgument));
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
