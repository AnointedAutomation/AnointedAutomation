// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// What an agent stands on. From 1 Meqabyan: God alone gives life, and the idols "do not truly
    /// live, they cannot give life." To be grounded in God is to stand on the source of being; to be
    /// grounded in an idol is to stand on what has no ground, so even an outwardly good deed cannot
    /// hold and drifts toward non-being.
    /// </summary>
    public class Grounding
    {
        private Grounding(string name, bool isInGod, double lifelessness)
        {
            Name = name;
            IsInGod = isInGod;
            this.lifelessness = lifelessness;
        }

        /// <summary>
        /// How little life the foundation can give, from 0.0 (the living God) to 1.0 (an utterly
        /// dead idol). This is how far a deed standing on it drifts toward non-being.
        /// </summary>
        private readonly double lifelessness;

        /// <summary>
        /// Gets whether the agent is grounded in the living God, the source of being.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool IsInGod
        {
            get;
        }

        /// <summary>
        /// Gets how much life this foundation gives, from 0.0 (none) to 1.0 (the living God). This is
        /// the Father's factor in the triadic rule (added in 1.1.0).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public double Life
        {
            get
            {
                return 1.0 - lifelessness;
            }
        }

        /// <summary>
        /// Bears a deed on this foundation. What stands on the living God keeps its life unchanged;
        /// what stands on an idol loses life and gains disorder, because the foundation cannot hold.
        /// </summary>
        /// <param name="deed">The resolution of the deed as God's character read it.</param>
        /// <returns>The deed as its foundation can sustain it.</returns>
        public Resolution Bear(Resolution deed)
        {
            if (deed == null)
            {
                throw new System.ArgumentNullException(nameof(deed));
            }

            if (IsInGod)
            {
                return deed;
            }

            double coherence = deed.Coherence * (1.0 - lifelessness);
            double disorder = deed.Disorder;
            if (lifelessness > disorder)
            {
                disorder = lifelessness;
            }

            return new Resolution(coherence, disorder, deed.Readings, deed.Restoration);
        }

        /// <summary>
        /// Grounded in a divided heart, partly toward God and partly toward an idol: the lukewarm and
        /// the double-minded. "How long will you waver between two opinions?" (1 Kings 18:21);
        /// "a double-minded man, unstable in all he does" (James 1:8); "because you are lukewarm" (Revelation 3:16).
        /// A deed on a divided foundation keeps part of its life and drifts part of the way.
        /// </summary>
        /// <returns>A divided grounding, between the living God and a dead idol.</returns>
        public static Grounding Divided()
        {
            return new Grounding("a divided heart", false, 0.25);
        }

        /// <summary>
        /// Grounded in nothing at all: the house built on sand, which fell with a great crash
        /// (Matthew 7:26-27). Its <see cref="Life"/> is zero, so under the triadic rule a deed on it
        /// coheres not at all (added in 1.1.0).
        /// </summary>
        /// <returns>A groundless foundation.</returns>
        public static Grounding Groundless()
        {
            return new Grounding("nothing", false, 1.0);
        }

        /// <summary>
        /// Gets the name of what the agent is grounded in.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name
        {
            get;
        }

        /// <summary>
        /// Grounded in the living God, the one who gives life (1 Meqabyan 1; John 14:6, "the life").
        /// </summary>
        /// <returns>A grounding in God.</returns>
        public static Grounding InGod()
        {
            return new Grounding("God", true, 0.0);
        }

        /// <summary>
        /// Grounded in an idol, which cannot give life (1 Meqabyan 1). A deed standing on it drifts
        /// toward non-being.
        /// </summary>
        /// <param name="name">The name of the idol.</param>
        /// <returns>A grounding in an idol.</returns>
        public static Grounding InIdol(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new System.ArgumentNullException(nameof(name));
            }

            return new Grounding(name, false, 0.5);
        }
    }
}
