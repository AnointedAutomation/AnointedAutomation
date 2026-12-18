// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Units
{
    /// <summary>
    /// Whether a temperature unit measures an absolute temperature or a temperature difference.
    /// </summary>
    public enum TemperatureKind
    {
        /// <summary>Not a temperature unit.</summary>
        None = 0,

        /// <summary>An absolute temperature, for example kelvin or Celsius.</summary>
        Absolute = 1,

        /// <summary>A temperature difference, for example kelvin delta or Celsius delta.</summary>
        Difference = 2
    }
}
