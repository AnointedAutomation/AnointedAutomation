// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.SEO.Redirects
{
    /// <summary>What to do with a trailing slash on a path.</summary>
    public enum TrailingSlashMode
    {
        /// <summary>Leave the path as it is.</summary>
        None = 0,

        /// <summary>Keep the slash that is there, add nothing.</summary>
        Keep = 1,

        /// <summary>Append a slash when the path has none.</summary>
        Add = 2,

        /// <summary>Remove a trailing slash (except on the root path).</summary>
        Remove = 3
    }
}
