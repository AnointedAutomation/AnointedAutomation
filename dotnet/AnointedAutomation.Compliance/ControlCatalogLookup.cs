// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

using static AnointedAutomation.Compliance.FrameworkDefinitions;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Looks a control up in a catalog by id.
    /// </summary>
    internal static class ControlCatalogLookup
    {
        /// <summary>
        /// Finds a control by its id.
        /// </summary>
        /// <param name="catalog">The catalog to search.</param>
        /// <param name="controlId">The id to look for.</param>
        /// <returns>The definition, or null when no control carries that id.</returns>
        public static FrameworkControlDefinition? Find(IReadOnlyList<FrameworkControlDefinition> catalog, string controlId)
        {
            return catalog.FirstOrDefault(definition => string.Equals(definition.Id, controlId, StringComparison.Ordinal));
        }
    }
}
