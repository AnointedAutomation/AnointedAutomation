// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


// Derived from Stride via the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp.

using System;

namespace AnointedAutomation.Algorithms.Color
{
    /// <summary>
    /// One brightness channel of a color, converted between the screen's sRGB encoding and linear light. Blending and
    /// lighting are correct in linear light; a stored color is usually sRGB.
    /// </summary>
    public static class SrgbColor
    {

        /// <summary>
        /// Converts one linear light channel to its sRGB encoding, as the fork's <c>MathUtil.LinearToSRgb(float)</c> does.
        /// </summary>
        /// <param name="value">The linear light channel, usually in [0, 1].</param>
        /// <returns>The sRGB channel, usually in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
        /// <example>Mid linear light: <c>LinearToSRgb(0.21404114048223255)</c> returns 0.5.</example>
        [Algorithm(
            "linear-to-srgb",
            "Convert color brightness from linear light back to the screen (sRGB) for storage and display.",
            "value (double, 0 to 1)",
            "double, sRGB",
            "linear-to-srgb 0.21404114048223255 => 0.5",
            "srgb-colorimetry",
            "IEC 61966-2-1:1999, Specification for the synthesis of standard chromaticity coordinates.",
            "Defined for channel values in [0, 1]; no gamut or color-management conversion.",
            Evidence.Proven,
            "display")]
        public static double LinearToSRgb(double value)
        {
            InputGuard.NotNaN(value, nameof(value));
            if (value < 0.0031308)
            {
                return value * 12.92;
            }

            return (1.055 * Math.Pow(value, 1 / 2.4)) - 0.055;
        }
        /// <summary>
        /// Converts one sRGB channel to linear light, as the fork's <c>MathUtil.SRgbToLinear(float)</c> does.
        /// </summary>
        /// <param name="value">The sRGB channel, usually in [0, 1].</param>
        /// <returns>The linear light value, usually in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
        /// <example>A mid grey on screen: <c>SRgbToLinear(0.5)</c> returns 0.21404114048223255.</example>
        [Algorithm(
            "srgb-to-linear",
            "Convert color brightness from the screen (sRGB) to linear light for correct blending and lighting.",
            "value (double, 0 to 1)",
            "double, linear light",
            "srgb-to-linear 0.5 => 0.21404114048223255",
            "srgb-colorimetry",
            "IEC 61966-2-1:1999, Specification for the synthesis of standard chromaticity coordinates.",
            "Defined for channel values in [0, 1]; no gamut or color-management conversion.",
            Evidence.Proven,
            "display")]
        public static double SRgbToLinear(double value)
        {
            InputGuard.NotNaN(value, nameof(value));
            if (value < 0.04045)
            {
                return value / 12.92;
            }

            return Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
