// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Processes variable declarations, assignments and tuple deconstruction in the ownership flow.
    /// </summary>
    internal static class OwnershipAssignmentProcessor
    {

    internal static void ProcessAssignmentOperation(IOperation operation, Step step, OwnershipAnalysisContext context)
    {
        IDeconstructionAssignmentOperation? deconstruction = operation as IDeconstructionAssignmentOperation;
        if (deconstruction != null)
        {
            ProcessDeconstructionAssignment(deconstruction, step, context);
            return;
        }
        ISimpleAssignmentOperation? simple = operation as ISimpleAssignmentOperation;
        if (simple != null)
        {
            ProcessTargetValuePair(simple.Target, simple.Value, step, context);
            return;
        }
        ICoalesceAssignmentOperation? coalesce = operation as ICoalesceAssignmentOperation;
        if (coalesce != null)
        {
            ProcessTargetValuePair(coalesce.Target, coalesce.Value, step, context);
            return;
        }
        ICompoundAssignmentOperation? compound = operation as ICompoundAssignmentOperation;
        if (compound != null)
        {
            ProcessTargetValuePair(compound.Target, compound.Value, step, context);
        }
    }


    internal static void ProcessDeconstructionAssignment(
        IDeconstructionAssignmentOperation deconstruction,
        Step step,
        OwnershipAnalysisContext context)
    {
        ProcessDeconstructionPair(deconstruction.Target, deconstruction.Value, step, context);
    }

    private static void ProcessDeconstructionPair(
        IOperation target,
        IOperation value,
        Step step,
        OwnershipAnalysisContext context)
    {
        ITupleOperation? tupleTarget = target as ITupleOperation;
        ITupleOperation? tupleValue = Unwrap(value) as ITupleOperation;
        if (tupleTarget != null
            && tupleValue != null
            && tupleTarget.Elements.Length == tupleValue.Elements.Length)
        {
            int[] valueResources = new int[tupleValue.Elements.Length];
            for (int index = 0; index < tupleValue.Elements.Length; index++)
            {
                valueResources[index] = OwnershipFlowAnalysis.GetOrCreateResource(tupleValue.Elements[index], step, context);
            }
            for (int index = 0; index < tupleTarget.Elements.Length; index++)
            {
                BindDeconstructionElement(tupleTarget.Elements[index], tupleValue.Elements[index], valueResources[index], step, context);
            }
            return;
        }
        int singleValueResource = OwnershipFlowAnalysis.GetOrCreateResource(value, step, context);
        ISymbol? targetSymbol = TryGetVariableSymbol(target, context);
        if (targetSymbol != null)
        {
            IParameterSymbol? parameter = targetSymbol as IParameterSymbol;
            if (parameter != null && (parameter.RefKind == RefKind.Out || parameter.RefKind == RefKind.Ref))
            {
                ProcessParameterAssignment(parameter, value, step, context);
                return;
            }
            step.State.SetBinding(targetSymbol, singleValueResource >= 0 ? singleValueResource : context.NoneResourceId);
            return;
        }
        ProcessTargetChildren(target, step, context);
        OwnershipFlowAnalysis.RecordStoreEscape(target, value, singleValueResource, step, context);
    }

    private static void BindDeconstructionElement(
        IOperation target,
        IOperation value,
        int valueResource,
        Step step,
        OwnershipAnalysisContext context)
    {
        ITupleOperation? nestedTarget = target as ITupleOperation;
        ITupleOperation? nestedValue = Unwrap(value) as ITupleOperation;
        if (nestedTarget != null
            && nestedValue != null
            && nestedTarget.Elements.Length == nestedValue.Elements.Length)
        {
            int[] nestedResources = new int[nestedValue.Elements.Length];
            for (int index = 0; index < nestedValue.Elements.Length; index++)
            {
                nestedResources[index] = OwnershipFlowAnalysis.GetOrCreateResource(nestedValue.Elements[index], step, context);
            }
            for (int index = 0; index < nestedTarget.Elements.Length; index++)
            {
                BindDeconstructionElement(nestedTarget.Elements[index], nestedValue.Elements[index], nestedResources[index], step, context);
            }
            return;
        }
        ISymbol? targetSymbol = TryGetVariableSymbol(target, context);
        if (targetSymbol != null)
        {
            IParameterSymbol? parameter = targetSymbol as IParameterSymbol;
            if (parameter != null && (parameter.RefKind == RefKind.Out || parameter.RefKind == RefKind.Ref))
            {
                ProcessParameterAssignment(parameter, value, step, context);
                return;
            }
            step.State.SetBinding(targetSymbol, valueResource >= 0 ? valueResource : context.NoneResourceId);
            return;
        }
        ProcessTargetChildren(target, step, context);
        OwnershipFlowAnalysis.RecordStoreEscape(target, value, valueResource, step, context);
    }


    internal static void ProcessParameterAssignment(
        IParameterSymbol parameter,
        IOperation value,
        Step step,
        OwnershipAnalysisContext context)
    {
        int valueResource = OwnershipFlowAnalysis.GetOrCreateResource(value, step, context);
        ResourceFacts? facts = step.State.GetResourceFacts(valueResource);
        bool transfers = OwnershipSymbols.HasTransfersOwnership(parameter);
        bool ownerValue = facts != null && facts.Provenance == Provenance.Owner;
        bool accepted = transfers && ownerValue;
        if (accepted && valueResource >= 0)
        {
            step.State.Transition(valueResource, OwnerStates.Moved);
        }
        OwnershipFlowAnalysis.RecordEscape(EscapeSiteKind.OutParameter, value, valueResource, step, context, accepted);
        step.State.SetBinding(parameter, valueResource >= 0 ? valueResource : context.NoneResourceId);
    }


    internal static void ProcessTargetChildren(IOperation target, Step step, OwnershipAnalysisContext context)
    {
        IMemberReferenceOperation? member = target as IMemberReferenceOperation;
        if (member != null && member.Instance != null)
        {
            OwnershipFlowAnalysis.GetOrCreateResource(member.Instance, step, context);
        }
        IArrayElementReferenceOperation? element = target as IArrayElementReferenceOperation;
        if (element != null)
        {
            OwnershipFlowAnalysis.GetOrCreateResource(element.ArrayReference, step, context);
            foreach (IOperation index in element.Indices)
            {
                OwnershipFlowAnalysis.GetOrCreateResource(index, step, context);
            }
        }
    }


    internal static void ProcessTargetValuePair(
        IOperation target,
        IOperation value,
        Step step,
        OwnershipAnalysisContext context)
    {
        ISymbol? targetSymbol = TryGetVariableSymbol(target, context);
        if (targetSymbol != null)
        {
            ProcessVariableTarget(targetSymbol, value, step, context);
            return;
        }

        ProcessTargetChildren(target, step, context);
        ITupleOperation? tupleTarget = Unwrap(target) as ITupleOperation;
        if (tupleTarget != null)
        {
            ProcessTupleStoreTargets(tupleTarget, value, step, context);
            return;
        }
        int valueResource = OwnershipFlowAnalysis.GetOrCreateResource(value, step, context);
        OwnershipFlowAnalysis.RecordStoreEscape(target, value, valueResource, step, context);
    }

    internal static void ProcessTupleStoreElement(IOperation element, Step step, OwnershipAnalysisContext context)
    {
        ISymbol? targetSymbol = TryGetVariableSymbol(element, context);
        if (targetSymbol != null)
        {
            ProcessTupleStoreSymbol(targetSymbol, element, step, context);
            return;
        }
        ProcessTargetChildren(element, step, context);
        ITupleOperation? nestedTuple = Unwrap(element) as ITupleOperation;
        if (nestedTuple != null)
        {
            ProcessTupleStoreTargets(nestedTuple, element, step, context);
        }
    }

    internal static void ProcessTupleStoreSymbol(ISymbol targetSymbol, IOperation element, Step step, OwnershipAnalysisContext context)
    {
        IParameterSymbol? parameter = targetSymbol as IParameterSymbol;
        if (parameter == null || (parameter.RefKind != RefKind.Out && parameter.RefKind != RefKind.Ref))
        {
            step.State.SetBinding(targetSymbol, context.NoneResourceId);
            return;
        }
        int resourceId = context.NoneResourceId;
        if (OwnershipSymbols.IsOwnerType(parameter.Type))
        {
            resourceId = context.GetOrCreateOperationResource(element);
            step.State.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Owner, true));
        }
        else if (OwnershipSymbols.IsLeaseType(parameter.Type))
        {
            resourceId = context.GetOrCreateOperationResource(element);
            step.State.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Lease, false));
        }
        step.State.SetBinding(parameter, resourceId);
    }

    internal static void ProcessTupleStoreTargets(
        ITupleOperation tupleTarget,
        IOperation value,
        Step step,
        OwnershipAnalysisContext context)
    {
        ITupleOperation? tupleValue = Unwrap(value) as ITupleOperation;
        if (tupleValue != null && tupleTarget.Elements.Length == tupleValue.Elements.Length)
        {
            for (int index = 0; index < tupleTarget.Elements.Length; index++)
            {
                ProcessTargetValuePair(tupleTarget.Elements[index], tupleValue.Elements[index], step, context);
            }
            return;
        }

        OwnershipFlowAnalysis.GetOrCreateResource(value, step, context);
        for (int index = 0; index < tupleTarget.Elements.Length; index++)
        {
            ProcessTupleStoreElement(tupleTarget.Elements[index], step, context);
        }
    }


    internal static void ProcessVariableDeclaration(IOperation operation, Step step, OwnershipAnalysisContext context)
    {
        IVariableDeclarationGroupOperation? group = operation as IVariableDeclarationGroupOperation;
        if (group != null)
        {
            foreach (IVariableDeclarationOperation declaration in group.Declarations)
            {
                ProcessVariableDeclaration(declaration, step, context);
            }
            return;
        }
        IVariableDeclarationOperation? single = operation as IVariableDeclarationOperation;
        if (single != null)
        {
            foreach (IVariableDeclaratorOperation declarator in single.Declarators)
            {
                ProcessVariableDeclarator(declarator, single.Initializer, step, context);
            }
            return;
        }
        IVariableDeclaratorOperation? declaratorOperation = operation as IVariableDeclaratorOperation;
        if (declaratorOperation != null)
        {
            ProcessVariableDeclarator(declaratorOperation, null, step, context);
        }
    }


    internal static void ProcessVariableDeclarator(
        IVariableDeclaratorOperation declarator,
        IVariableInitializerOperation? declarationInitializer,
        Step step,
        OwnershipAnalysisContext context)
    {
        IVariableInitializerOperation? initializer = declarator.Initializer;
        if (initializer == null)
        {
            initializer = declarationInitializer;
        }
        if (initializer == null)
        {
            step.State.SetBinding(declarator.Symbol, context.NoneResourceId);
            return;
        }
        int resource = OwnershipFlowAnalysis.GetOrCreateResource(initializer.Value, step, context);
        step.State.SetBinding(declarator.Symbol, resource >= 0 ? resource : context.NoneResourceId);
    }


    internal static void ProcessVariableTarget(
        ISymbol targetSymbol,
        IOperation value,
        Step step,
        OwnershipAnalysisContext context)
    {
        IParameterSymbol? parameter = targetSymbol as IParameterSymbol;
        if (parameter != null && (parameter.RefKind == RefKind.Out || parameter.RefKind == RefKind.Ref))
        {
            ProcessParameterAssignment(parameter, value, step, context);
            return;
        }

        int resource = OwnershipFlowAnalysis.GetOrCreateResource(value, step, context);
        step.State.SetBinding(targetSymbol, resource >= 0 ? resource : context.NoneResourceId);
    }


    internal static ISymbol? TryGetVariableSymbol(IOperation operation, OwnershipAnalysisContext? context = null)
    {
        IOperation current = Unwrap(operation);
        ILocalReferenceOperation? localReference = current as ILocalReferenceOperation;
        if (localReference != null)
        {
            return localReference.Local;
        }
        IParameterReferenceOperation? parameterReference = current as IParameterReferenceOperation;
        if (parameterReference != null)
        {
            return parameterReference.Parameter;
        }
        IFlowCaptureReferenceOperation? flowCaptureReference = current as IFlowCaptureReferenceOperation;
        if (flowCaptureReference != null && context != null)
        {
            int resourceId;
            ResourceFacts? facts;
            ISymbol? symbol;
            if (context.TryGetFlowCapture(context.CurrentCfg, flowCaptureReference.Id, out resourceId, out facts, out symbol)
                && symbol != null)
            {
                return symbol;
            }
        }
        IDeclarationExpressionOperation? declaration = current as IDeclarationExpressionOperation;
        if (declaration != null)
        {
            return TryGetVariableSymbol(declaration.Expression, context);
        }
        return null;
    }


    internal static IOperation Unwrap(IOperation operation)
    {
        IOperation current = operation;
        while (true)
        {
            IConversionOperation? conversion = current as IConversionOperation;
            if (conversion != null)
            {
                current = conversion.Operand;
                continue;
            }
            IParenthesizedOperation? parenthesized = current as IParenthesizedOperation;
            if (parenthesized != null)
            {
                current = parenthesized.Operand;
                continue;
            }
            return current;
        }
    }
    }
}
