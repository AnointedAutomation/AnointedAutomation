// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One Person of the Trinity. Each Person is distinct from the others by relation of origin alone
    /// (the Father unbegotten, the Son begotten, the Spirit proceeding), and each is wholly the one
    /// God: every Person holds the same single <see cref="Essence"/>, not a share or a copy of it.
    /// This guards against both errors at once. Against modalism, the Persons are three objects that
    /// exist together and are never equal to one another (the Son prays to the Father, the Father
    /// sends the Spirit, John 14:16). Against tritheism, there is only one essence instance among
    /// them ("the LORD our God, the LORD is one", Deuteronomy 6:4).
    /// </summary>
    public sealed class DivinePerson
    {
        internal DivinePerson(
            DivinePersonKind kind,
            string name,
            string origin,
            string appropriation,
            string scripture,
            DivineCharacter essence)
        {
            if (essence == null)
            {
                throw new System.ArgumentNullException(nameof(essence));
            }

            Kind = kind;
            Name = name;
            Origin = origin;
            Appropriation = appropriation;
            Scripture = scripture;
            Essence = essence;
        }

        /// <summary>
        /// Gets the part of the one undivided work that Scripture appropriates to this Person: the
        /// Father grounds, the Son conforms (all things made through the Word), the Spirit empowers
        /// and completes. Appropriation is not division; every Person is at work in every work.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Appropriation
        {
            get;
        }

        /// <summary>
        /// Gets the attributes of God this Person possesses: all of them, because they belong to the
        /// one essence, never to one Person apart from the others.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public System.Collections.Generic.IReadOnlyList<DivineAttribute> Attributes
        {
            get
            {
                return Essence.Facets;
            }
        }

        /// <summary>
        /// Gets the one divine essence this Person is. The same instance for all three Persons.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public DivineCharacter Essence
        {
            get;
        }

        /// <summary>Gets which Person this is.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public DivinePersonKind Kind
        {
            get;
        }

        /// <summary>Gets the name of this Person.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Name
        {
            get;
        }

        /// <summary>
        /// Gets this Person's relation of origin, as confessed in the Nicene Creed. This is the only
        /// thing that distinguishes one Person from another.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Origin
        {
            get;
        }

        /// <summary>Gets the Scripture this Person is confessed from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Scripture
        {
            get;
        }

        /// <summary>
        /// Whether this Person and another are the one God, sharing the very same essence.
        /// </summary>
        /// <param name="other">Another Person.</param>
        /// <returns><c>true</c> when both are the same single essence.</returns>
        public bool IsSameEssenceAs(DivinePerson other)
        {
            if (other == null)
            {
                throw new System.ArgumentNullException(nameof(other));
            }

            return ReferenceEquals(Essence, other.Essence);
        }

        /// <summary>
        /// Whether this is the same Person as another. The Father is not the Son, and the Son is not
        /// the Spirit, even though each is wholly God.
        /// </summary>
        /// <param name="other">Another Person.</param>
        /// <returns><c>true</c> only for the same Person.</returns>
        public bool IsSamePersonAs(DivinePerson other)
        {
            if (other == null)
            {
                throw new System.ArgumentNullException(nameof(other));
            }

            return Kind == other.Kind && IsSameEssenceAs(other);
        }
    }
}
