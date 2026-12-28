// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Reasoning;
using System.Collections.Generic;

namespace AnointedAutomation.Testing.Providers
{
    internal static class ProviderQueries
    {
        internal static Query AbortionViolatesLove()
        {
            return new Query(
                new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")),
                new List<Circumstance>());
        }
    }
}
