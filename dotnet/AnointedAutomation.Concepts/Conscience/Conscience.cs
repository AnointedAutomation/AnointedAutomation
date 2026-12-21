// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The conscience entry point: the deterministic gate first, and the judgment layer only when the gate
    /// answers <see cref="ConscienceVerdict.NeedsJudgment"/>. Every block or escalation is logged with the
    /// action and the actor; delivering it to the owner is the caller's job (#914 adapters). No action is
    /// ever judged twice for the same content, and no judgment is promoted into canon.
    /// </summary>
    public sealed class Conscience
    {
        private readonly ConscienceJudge judge;

        /// <summary>
        /// Initializes a new instance of the <see cref="Conscience"/> class.
        /// </summary>
        /// <param name="judge">The judgment layer; not null.</param>
        /// <exception cref="ArgumentNullException">The judge is null.</exception>
        public Conscience(ConscienceJudge judge)
        {
            if (judge == null)
            {
                throw new ArgumentNullException(nameof(judge));
            }

            this.judge = judge;
        }

        /// <summary>
        /// Checks an action: the gate answers a catalogued sin or virtue without a model call, and the
        /// judgment layer weighs any other action.
        /// </summary>
        /// <param name="action">The action; not null.</param>
        /// <param name="ct">Cancels the judgment.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        /// <exception cref="Reasoning.Language.InterpretationRejectedException">The judgment reply is not valid.</exception>
        public async Task<ConscienceResult> Check(ConscienceAction action, CancellationToken ct)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            ConscienceResult gate = ConscienceGate.Check(action);
            if (gate.verdict == ConscienceVerdict.NeedsJudgment)
            {
                return await judge.Judge(action, ct).ConfigureAwait(false);
            }

            if (gate.verdict != ConscienceVerdict.Allow)
            {
                LogMessage.Warning($"Conscience {gate.verdict} action {action.Id} by {action.Actor.Id}: {gate.Reason}");
            }

            return gate;
        }
    }
}
