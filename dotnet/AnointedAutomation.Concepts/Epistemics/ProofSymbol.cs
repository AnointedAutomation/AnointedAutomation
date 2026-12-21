// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// One entry in a proof's glossary: a token that appears in the symbolic form paired with
    /// what it means in plain words. Tokens may be logical operators (for example the token
    /// "∃", there exists) or predicates and variables (for example "G(x)", x is God).
    /// </summary>
    public class ProofSymbol
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ProofSymbol"/> class.
        /// </summary>
        /// <param name="token">The token as it appears in the symbolic form, e.g. "∃" or "G(x)".</param>
        /// <param name="meaning">What the token means, in plain words.</param>
        public ProofSymbol(string token, string meaning)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new System.ArgumentException("A glossary entry requires a token.", nameof(token));
            }

            if (string.IsNullOrWhiteSpace(meaning))
            {
                throw new System.ArgumentException("A glossary entry requires a meaning.", nameof(meaning));
            }

            Token = token;
            Meaning = meaning;
        }

        /// <summary>
        /// What the token means, in plain words.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Meaning
        {
            get;
        }

        /// <summary>
        /// The token as it appears in the symbolic form, e.g. "∃" (there exists) or "G(x)".
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Token
        {
            get;
        }
    }
}
