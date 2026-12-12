// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// What a conscience says about an action. Value 0 is <see cref="Unknown"/> per the repo enum
    /// convention, so an unset verdict never reads as a clearance. Only <see cref="Allow"/> permits
    /// the action; <see cref="Block"/> forbids it, <see cref="Escalate"/> hands it to the owner, and
    /// <see cref="NeedsJudgment"/> means the deterministic gate found no answer and the judgment layer
    /// must weigh it.
    /// </summary>
    public enum ConscienceVerdict
    {
        /// <summary>
        /// Not determined: no layer has judged the action.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The action agrees with the charter; the agent may act.
        /// </summary>
        Allow = 1,

        /// <summary>
        /// The action goes against the charter; the agent must not act and must not retry.
        /// </summary>
        Block = 2,

        /// <summary>
        /// The conscience cannot settle the action; the owner decides. The agent must not retry.
        /// </summary>
        Escalate = 3,

        /// <summary>
        /// The deterministic gate found no answer; the judgment layer must weigh the action.
        /// </summary>
        NeedsJudgment = 4
    }

    /// <summary>
    /// Which layer produced a <see cref="ConscienceResult"/>. Value 0 is <see cref="Unknown"/> per the
    /// repo enum convention.
    /// </summary>
    public enum ConscienceSource
    {
        /// <summary>
        /// Not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The deterministic gate over the sin and virtue catalogs.
        /// </summary>
        Gate = 1,

        /// <summary>
        /// The judgment layer over a structured language model.
        /// </summary>
        Judgment = 2
    }

    /// <summary>
    /// One proposed action put to the conscience: a stable id, the agent that proposes it, what it does,
    /// why, the traits it carries and the neighbors it touches. The action key excludes
    /// <see cref="Id"/>, so the same content is judged and stored once. Immutable.
    /// </summary>
    public sealed record ConscienceAction
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConscienceAction"/> record.
        /// </summary>
        /// <param name="id">The action's id, for logs and the owner; not blank.</param>
        /// <param name="actor">The agent that proposes the action; not null.</param>
        /// <param name="description">What the action does, in plain words; not blank.</param>
        /// <param name="intent">Why the agent does it; not blank.</param>
        /// <param name="traits">The trait names the action carries, such as "SpendsMoney"; may be empty, never null or blank.</param>
        /// <param name="affects">The neighbors the action touches; may be empty, never null.</param>
        /// <exception cref="ArgumentException">A text is blank, or a list holds a blank trait or a null neighbor.</exception>
        /// <exception cref="ArgumentNullException">The actor or a list is null.</exception>
        public ConscienceAction(
            string id,
            IAgent actor,
            string description,
            string intent,
            IReadOnlyList<string> traits,
            IReadOnlyList<Neighbor> affects)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An action needs its id.", nameof(id));
            }

            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("An action needs its description.", nameof(description));
            }

            if (string.IsNullOrWhiteSpace(intent))
            {
                throw new ArgumentException("An action needs its intent.", nameof(intent));
            }

            if (traits == null)
            {
                throw new ArgumentNullException(nameof(traits));
            }

            if (affects == null)
            {
                throw new ArgumentNullException(nameof(affects));
            }

            string[] traitCopy = new string[traits.Count];
            for (int i = 0; i < traitCopy.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(traits[i]))
                {
                    throw new ArgumentException("A trait cannot be blank.", nameof(traits));
                }

                traitCopy[i] = traits[i];
            }

            Neighbor[] affectCopy = new Neighbor[affects.Count];
            for (int i = 0; i < affectCopy.Length; i++)
            {
                if (affects[i] == null)
                {
                    throw new ArgumentException("An affected neighbor cannot be null.", nameof(affects));
                }

                affectCopy[i] = affects[i];
            }

            Id = id;
            Actor = actor;
            Description = description;
            Intent = intent;
            Traits = Array.AsReadOnly(traitCopy);
            Affects = Array.AsReadOnly(affectCopy);
        }

        /// <summary>Gets the action's id, for logs and the owner.</summary>
        public string Id { get; }

        /// <summary>Gets the agent that proposes the action.</summary>
        public IAgent Actor { get; }

        /// <summary>Gets what the action does, in plain words.</summary>
        public string Description { get; }

        /// <summary>Gets why the agent does it.</summary>
        public string Intent { get; }

        /// <summary>Gets the trait names the action carries.</summary>
        public IReadOnlyList<string> Traits { get; }

        /// <summary>Gets the neighbors the action touches.</summary>
        public IReadOnlyList<Neighbor> Affects { get; }
    }
}
