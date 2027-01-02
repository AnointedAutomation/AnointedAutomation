// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Pipelines
{

    /// <summary>
    /// One stage result with its value erased to <see cref="object"/>, so every stage in a pipeline shares one
    /// delegate shape.
    /// </summary>
    internal readonly struct StageResultBox
    {
        private readonly StageOutcomeKind kind;
        private readonly string? reason;
        private readonly object? value;

        private StageResultBox(StageOutcomeKind kind, object? value, string? reason)
        {
            this.kind = kind;
            this.value = value;
            this.reason = reason;
        }

        /// <summary>Gets the stage outcome kind.</summary>
        internal StageOutcomeKind Kind
        {
            get
            {
                return kind;
            }
        }

        /// <summary>Gets the stop or fail reason, null for <see cref="StageOutcomeKind.Continue"/>.</summary>
        internal string? Reason
        {
            get
            {
                return reason;
            }
        }

        /// <summary>Gets the value passed to the next stage, null for <see cref="StageOutcomeKind.Stop"/> and <see cref="StageOutcomeKind.Fail"/>.</summary>
        internal object? Value
        {
            get
            {
                return value;
            }
        }

        /// <summary>Creates a continue box holding the value for the next stage.</summary>
        /// <param name="value">The value for the next stage.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Continue(object? value)
        {
            return new StageResultBox(StageOutcomeKind.Continue, value, null);
        }

        /// <summary>Creates a fail box with the reason.</summary>
        /// <param name="reason">The non-blank fail reason.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Fail(string? reason)
        {
            return new StageResultBox(StageOutcomeKind.Fail, null, reason);
        }

        /// <summary>Creates a stop box with the reason.</summary>
        /// <param name="reason">The non-blank stop reason.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Stop(string? reason)
        {
            return new StageResultBox(StageOutcomeKind.Stop, null, reason);
        }
    }
}
