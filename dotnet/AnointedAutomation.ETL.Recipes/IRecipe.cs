// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// The inputs and parameters of one recipe execution. Inputs are already read and column-mapped; the
    /// implementation must not touch the file system.
    /// </summary>
    public sealed class RecipeExecutionContext
    {
        /// <summary>
        /// Creates the execution context.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        /// <param name="inputs">The input tables keyed by input id.</param>
        /// <param name="parameters">The resolved parameters.</param>
        /// <param name="sinceUtc">The incremental watermark, or null for a full run.</param>
        /// <param name="isIncremental">True when a watermark was supplied.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        public RecipeExecutionContext(
            RecipeSpec spec,
            IReadOnlyDictionary<string, Table> inputs,
            RecipeParameters parameters,
            string? sinceUtc,
            bool isIncremental,
            CancellationToken cancellationToken)
            : this(spec, inputs, parameters, sinceUtc, isIncremental, cancellationToken, new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal))
        {
        }

        /// <summary>
        /// Creates the execution context with previously processed incremental keys.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        /// <param name="inputs">The input tables keyed by input id.</param>
        /// <param name="parameters">The resolved parameters.</param>
        /// <param name="sinceUtc">The incremental watermark, or null for a full run.</param>
        /// <param name="isIncremental">True when a watermark was supplied.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <param name="processedKeys">Keys already processed by a previous incremental run, keyed by input id.</param>
        public RecipeExecutionContext(
            RecipeSpec spec,
            IReadOnlyDictionary<string, Table> inputs,
            RecipeParameters parameters,
            string? sinceUtc,
            bool isIncremental,
            CancellationToken cancellationToken,
            IReadOnlyDictionary<string, IReadOnlyList<string>> processedKeys)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (inputs == null)
            {
                throw new ArgumentNullException(nameof(inputs));
            }

            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            Spec = spec;
            Inputs = new ReadOnlyDictionary<string, Table>(new Dictionary<string, Table>(inputs, StringComparer.Ordinal));
            Parameters = parameters;
            SinceUtc = sinceUtc;
            IsIncremental = isIncremental;
            CancellationToken = cancellationToken;
            ProcessedKeys = new Dictionary<string, IReadOnlyList<string>>(processedKeys, StringComparer.Ordinal);
        }

        /// <summary>Gets the caller cancellation token.</summary>
        public CancellationToken CancellationToken { get; }

        /// <summary>Gets the input tables keyed by input id.</summary>
        public IReadOnlyDictionary<string, Table> Inputs { get; }

        /// <summary>Gets whether a watermark was supplied.</summary>
        public bool IsIncremental { get; }

        /// <summary>Gets the resolved parameters.</summary>
        public RecipeParameters Parameters { get; }

        /// <summary>
        /// Gets keys already processed by a previous incremental run, keyed by input id; empty for a full run.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ProcessedKeys { get; }

        /// <summary>Gets the incremental watermark, or null for a full run.</summary>
        public string? SinceUtc { get; }

        /// <summary>Gets the recipe spec.</summary>
        public RecipeSpec Spec { get; }

        /// <summary>
        /// Gets an input table by id.
        /// </summary>
        /// <param name="id">The input id.</param>
        /// <returns>The table.</returns>
        /// <exception cref="RecipeInputException">The input id is not part of the recipe.</exception>
        public Table Input(string id)
        {
            if (Inputs.TryGetValue(id, out Table? table))
            {
                return table;
            }

            throw new RecipeInputException("The input '" + id + "' is not part of recipe '" + Spec.Id + "'.");
        }
    }

    /// <summary>
    /// The output rows and exact counts produced by one recipe execution.
    /// </summary>
    public sealed class RecipeExecutionResult
    {
        /// <summary>
        /// Creates the execution result.
        /// </summary>
        /// <param name="outputs">The output rows keyed by output id.</param>
        /// <param name="counts">The exact outcome counts keyed by stable code.</param>
        /// <param name="watermark">The optional watermark for the next incremental run.</param>
        public RecipeExecutionResult(
            IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs,
            IReadOnlyDictionary<string, long> counts,
            string? watermark)
            : this(outputs, counts, watermark, new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal))
        {
        }

        /// <summary>
        /// Creates the execution result with keys processed by this run.
        /// </summary>
        /// <param name="outputs">The output rows keyed by output id.</param>
        /// <param name="counts">The exact outcome counts keyed by stable code.</param>
        /// <param name="watermark">The optional watermark for the next incremental run.</param>
        /// <param name="processedKeys">Keys processed by this run, keyed by input id; used to extend incremental state.</param>
        public RecipeExecutionResult(
            IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs,
            IReadOnlyDictionary<string, long> counts,
            string? watermark,
            IReadOnlyDictionary<string, IReadOnlyList<string>> processedKeys)
        {
            if (outputs == null)
            {
                throw new ArgumentNullException(nameof(outputs));
            }

            if (counts == null)
            {
                throw new ArgumentNullException(nameof(counts));
            }

            Outputs = new ReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(outputs));
            Counts = new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(counts));
            Watermark = watermark;
            ProcessedKeys = new Dictionary<string, IReadOnlyList<string>>(processedKeys, StringComparer.Ordinal);
        }

        /// <summary>Gets the exact outcome counts keyed by stable code.</summary>
        public IReadOnlyDictionary<string, long> Counts { get; }

        /// <summary>Gets the output rows keyed by output id.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> Outputs { get; }

        /// <summary>
        /// Gets keys processed by this run, keyed by input id; empty when the recipe does not report any.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ProcessedKeys { get; }

        /// <summary>Gets the optional watermark for the next incremental run.</summary>
        public string? Watermark { get; }
    }

    /// <summary>
    /// A versioned recipe implementation. Recipes compose the existing DataMapper, DataQuality, Matching,
    /// Reporting and Reconciliation packages; they do not own a domain engine. Decision on #1980: plans,
    /// approvals, grants and manifests stay in this package until AnointedAutomation.ETL publishes reusable
    /// plan, approval, grant and manifest contracts; revisit when those contracts are available.
    /// </summary>
    public interface IRecipe
    {
        /// <summary>Gets the spec this implementation serves.</summary>
        RecipeSpec Spec { get; }

        /// <summary>
        /// Executes the recipe over the supplied inputs and parameters.
        /// </summary>
        /// <param name="context">The inputs, parameters and optional watermark.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The output rows and counts.</returns>
        Task<RecipeExecutionResult> ExecuteAsync(RecipeExecutionContext context, CancellationToken cancellationToken);
    }
}