// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The fixed list of scheduling APIs whose delegate arguments run concurrently, resolved once per compilation.
    /// </summary>
    internal sealed class ConcurrentOperations
    {
        private const string ConcurrentInvocationAttributeMetadataName = "AnointedAutomation.Ownership.ConcurrentInvocationAttribute";

        private readonly INamedTypeSymbol? _concurrentInvocationAttribute;
        private readonly INamedTypeSymbol? _parallel;
        private readonly List<RecognizedOperation> _recognizedOperations;
        private readonly INamedTypeSymbol? _thread;

        /// <summary>
        /// Resolves the recognized concurrent API symbols from the compilation.
        /// </summary>
        /// <param name="compilation">The compilation to resolve symbols from.</param>
        internal ConcurrentOperations(Compilation compilation)
        {
            INamedTypeSymbol? task = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
            INamedTypeSymbol? taskFactory = compilation.GetTypeByMetadataName("System.Threading.Tasks.TaskFactory");
            _parallel = compilation.GetTypeByMetadataName("System.Threading.Tasks.Parallel");
            INamedTypeSymbol? threadPool = compilation.GetTypeByMetadataName("System.Threading.ThreadPool");
            _thread = compilation.GetTypeByMetadataName("System.Threading.Thread");
            _concurrentInvocationAttribute = compilation.GetTypeByMetadataName(ConcurrentInvocationAttributeMetadataName);
            _recognizedOperations = new List<RecognizedOperation>();
            AddRecognized(_recognizedOperations, task, "Run");
            AddRecognized(_recognizedOperations, taskFactory, "StartNew");
            AddRecognized(_recognizedOperations, _parallel, "For");
            AddRecognized(_recognizedOperations, _parallel, "ForEach");
            AddRecognized(_recognizedOperations, _parallel, "Invoke");
            AddRecognized(_recognizedOperations, threadPool, "QueueUserWorkItem");
            AddRecognized(_recognizedOperations, threadPool, "UnsafeQueueUserWorkItem");
        }

        /// <summary>
        /// True when the delegate body of <paramref name="method"/> runs concurrently with itself
        /// (<c>Parallel.For</c> and <c>Parallel.ForEach</c>).
        /// </summary>
        /// <param name="method">The invoked method.</param>
        internal bool IsParallelSelfConcurrent(IMethodSymbol method)
        {
            INamedTypeSymbol? containingType = method.ContainingType;
            if (containingType == null)
            {
                return false;
            }

            if (!SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, _parallel))
            {
                return false;
            }

            return string.Equals(method.Name, "For", StringComparison.Ordinal)
                || string.Equals(method.Name, "ForEach", StringComparison.Ordinal);
        }

        /// <summary>
        /// True when <paramref name="method"/> is one of the recognized concurrent scheduling APIs or carries
        /// <c>ConcurrentInvocationAttribute</c>.
        /// </summary>
        /// <param name="method">The invoked method.</param>
        internal bool IsRecognizedConcurrent(IMethodSymbol method)
        {
            if (HasConcurrentInvocationAttribute(method))
            {
                return true;
            }

            INamedTypeSymbol? containingType = method.ContainingType;
            if (containingType == null)
            {
                return false;
            }

            INamedTypeSymbol original = containingType.OriginalDefinition;
            if (SymbolEqualityComparer.Default.Equals(original, _thread) && method.MethodKind == MethodKind.Constructor)
            {
                return true;
            }

            return _recognizedOperations.Any(operation =>
                SymbolEqualityComparer.Default.Equals(original, operation.ContainingType)
                && string.Equals(method.Name, operation.MethodName, StringComparison.Ordinal));
        }

        private static void AddRecognized(List<RecognizedOperation> operations, INamedTypeSymbol? containingType, string methodName)
        {
            if (containingType != null)
            {
                operations.Add(new RecognizedOperation(containingType, methodName));
            }
        }

        private bool HasConcurrentInvocationAttribute(IMethodSymbol method)
        {
            if (_concurrentInvocationAttribute == null)
            {
                return false;
            }

            return method.GetAttributes().Any(attribute =>
                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, _concurrentInvocationAttribute));
        }

        private sealed class RecognizedOperation
        {
            internal RecognizedOperation(INamedTypeSymbol containingType, string methodName)
            {
                ContainingType = containingType;
                MethodName = methodName;
            }

            internal INamedTypeSymbol ContainingType { get; }

            internal string MethodName { get; }
        }
    }
}
