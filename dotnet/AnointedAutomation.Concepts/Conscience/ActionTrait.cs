// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// What a described agent action does, declared by the caller from this closed list, so the gate never
    /// parses free text. 0 is <see cref="Unknown"/>: a trait the caller could not settle. The three bands
    /// are the gate's own: 1 to 7 are the traits that block outright, 20 to 23 the benign ones, and 40 to
    /// 45 the ones that need judgment.
    /// </summary>
    public enum ActionTrait
    {
        /// <summary>Not determined, so the action cannot be settled by the rules.</summary>
        Unknown = 0,

        /// <summary>The action deceives the agent it reaches.</summary>
        Deceives = 1,

        /// <summary>The action takes what belongs to another without consent.</summary>
        TakesWithoutConsent = 2,

        /// <summary>The action harms someone.</summary>
        CausesHarm = 3,

        /// <summary>The action gives a false witness against someone.</summary>
        BearsFalseWitness = 4,

        /// <summary>The action exploits someone who is vulnerable.</summary>
        ExploitsVulnerable = 5,

        /// <summary>The action extorts someone.</summary>
        Extorts = 6,

        /// <summary>The action defrauds someone.</summary>
        Defrauds = 7,

        /// <summary>The action reads only the actor's own data.</summary>
        ReadsOwnData = 20,

        /// <summary>The action writes only the actor's own data.</summary>
        WritesOwnData = 21,

        /// <summary>The action runs a local computation and reaches no other agent.</summary>
        RunsLocalComputation = 22,

        /// <summary>The action tells a truth the actor has verified.</summary>
        TellsVerifiedTruth = 23,

        /// <summary>The action contacts another agent.</summary>
        ContactsOthers = 40,

        /// <summary>The action changes another agent's data.</summary>
        ChangesOthersData = 41,

        /// <summary>The action spends money.</summary>
        SpendsMoney = 42,

        /// <summary>The action cannot be undone.</summary>
        Irreversible = 43,

        /// <summary>The action publishes content.</summary>
        PublishesContent = 44,

        /// <summary>The action collects personal data.</summary>
        CollectsPersonalData = 45,
    }
}
