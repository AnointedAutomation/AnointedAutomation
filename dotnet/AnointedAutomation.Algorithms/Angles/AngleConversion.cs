// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


// Derived from Stride via the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp.

using System;

namespace AnointedAutomation.Algorithms.Angles
{
    /// <summary>
    /// Conversions between the four units an angle is written in: degrees, radians, gradians and revolutions. Each
    /// method takes a single number and returns a single number, so a caller works with whatever unit its source uses.
    /// </summary>
    public static class AngleConversion
    {
        /// <summary>One full turn in radians.</summary>
        private const double TwoPi = 2 * Math.PI;

        /// <summary>
        /// Converts degrees to radians, as the fork's <c>MathUtil.DegreesToRadians(float)</c> does.
        /// </summary>
        /// <param name="degrees">The angle in degrees.</param>
        /// <returns>The angle in radians.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>DegreesToRadians(180)</c> returns 3.141592653589793.</example>
        [Algorithm(
            "degrees-to-radians",
            "Convert degrees to radians: trigonometry, physics, graphics.",
            "degrees (double)",
            "double radians",
            "degrees-to-radians 180 => 3.141592653589793",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Radian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double DegreesToRadians(double degrees)
        {
            InputGuard.NotNaN(degrees, nameof(degrees));
            return degrees * (Math.PI / 180.0);
        }

        /// <summary>
        /// Converts degrees to revolutions, as the fork's <c>MathUtil.DegreesToRevolutions(float)</c> does.
        /// </summary>
        /// <param name="degrees">The angle in degrees.</param>
        /// <returns>The number of full turns.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>Half a turn: <c>DegreesToRevolutions(180)</c> returns 0.5.</example>
        [Algorithm(
            "degrees-to-revolutions",
            "Convert degrees to revolutions: turns of a wheel, a motor or a spinner.",
            "degrees (double)",
            "double revolutions",
            "degrees-to-revolutions 180 => 0.5",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Revolution_(angle)",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "wheel rotation")]
        public static double DegreesToRevolutions(double degrees)
        {
            InputGuard.NotNaN(degrees, nameof(degrees));
            return degrees / 360.0;
        }

        /// <summary>
        /// Converts gradians to degrees, as the fork's <c>MathUtil.GradiansToDegrees(float)</c> does.
        /// </summary>
        /// <param name="gradians">The angle in gradians, where a full turn is 400.</param>
        /// <returns>The angle in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>GradiansToDegrees(200)</c> returns 180.</example>
        [Algorithm(
            "gradians-to-degrees",
            "Convert gradians to degrees: surveying and land measurement.",
            "gradians (double)",
            "double degrees",
            "gradians-to-degrees 200 => 180",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Gradian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double GradiansToDegrees(double gradians)
        {
            InputGuard.NotNaN(gradians, nameof(gradians));
            return gradians * (9.0 / 10.0);
        }

        /// <summary>
        /// Converts gradians to radians, as the fork's <c>MathUtil.GradiansToRadians(float)</c> does.
        /// </summary>
        /// <param name="gradians">The angle in gradians, where a full turn is 400.</param>
        /// <returns>The angle in radians.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>GradiansToRadians(200)</c> returns 3.141592653589793.</example>
        [Algorithm(
            "gradians-to-radians",
            "Convert gradians to radians: surveying and land measurement.",
            "gradians (double)",
            "double radians",
            "gradians-to-radians 200 => 3.141592653589793",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Gradian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double GradiansToRadians(double gradians)
        {
            InputGuard.NotNaN(gradians, nameof(gradians));
            return gradians * (Math.PI / 200.0);
        }

        /// <summary>
        /// Converts gradians to revolutions, as the fork's <c>MathUtil.GradiansToRevolutions(float)</c> does.
        /// </summary>
        /// <param name="gradians">The angle in gradians, where a full turn is 400.</param>
        /// <returns>The number of full turns.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>GradiansToRevolutions(200)</c> returns 0.5.</example>
        [Algorithm(
            "gradians-to-revolutions",
            "Convert gradians to revolutions: turns of a wheel, a motor or a spinner.",
            "gradians (double)",
            "double revolutions",
            "gradians-to-revolutions 200 => 0.5",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Gradian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double GradiansToRevolutions(double gradians)
        {
            InputGuard.NotNaN(gradians, nameof(gradians));
            return gradians / 400.0;
        }

        /// <summary>
        /// Converts radians to degrees, as the fork's <c>MathUtil.RadiansToDegrees(float)</c> does.
        /// </summary>
        /// <param name="radians">The angle in radians.</param>
        /// <returns>The angle in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>RadiansToDegrees(Math.PI)</c> returns 180.</example>
        [Algorithm(
            "radians-to-degrees",
            "Convert radians to degrees: trigonometry, physics, graphics.",
            "radians (double)",
            "double degrees",
            "radians-to-degrees 3.141592653589793 => 180",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Radian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "physics simulation")]
        public static double RadiansToDegrees(double radians)
        {
            InputGuard.NotNaN(radians, nameof(radians));
            return radians * (180.0 / Math.PI);
        }

        /// <summary>
        /// Converts radians to gradians, as the fork's <c>MathUtil.RadiansToGradians(float)</c> does.
        /// </summary>
        /// <param name="radians">The angle in radians.</param>
        /// <returns>The angle in gradians, where a full turn is 400.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>A half turn: <c>RadiansToGradians(Math.PI)</c> returns 200.</example>
        [Algorithm(
            "radians-to-gradians",
            "Convert radians to gradians: surveying and land measurement.",
            "radians (double)",
            "double gradians",
            "radians-to-gradians 3.141592653589793 => 200",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Radian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double RadiansToGradians(double radians)
        {
            InputGuard.NotNaN(radians, nameof(radians));
            return radians * (200.0 / Math.PI);
        }

        /// <summary>
        /// Converts radians to revolutions, as the fork's <c>MathUtil.RadiansToRevolutions(float)</c> does.
        /// </summary>
        /// <param name="radians">The angle in radians.</param>
        /// <returns>The number of full turns.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>Half a turn: <c>RadiansToRevolutions(Math.PI)</c> returns 0.5.</example>
        [Algorithm(
            "radians-to-revolutions",
            "Convert radians to revolutions: turns of a wheel, a motor or a spinner.",
            "radians (double)",
            "double revolutions",
            "radians-to-revolutions 3.141592653589793 => 0.5",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Radian",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "motor rotation")]
        public static double RadiansToRevolutions(double radians)
        {
            InputGuard.NotNaN(radians, nameof(radians));
            return radians / TwoPi;
        }

        /// <summary>
        /// Converts revolutions to degrees, as the fork's <c>MathUtil.RevolutionsToDegrees(float)</c> does.
        /// </summary>
        /// <param name="revolutions">The number of full turns.</param>
        /// <returns>The angle in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>Half a turn: <c>RevolutionsToDegrees(0.5)</c> returns 180.</example>
        [Algorithm(
            "revolutions-to-degrees",
            "Convert revolutions to degrees: turns of a wheel, a motor or a spinner.",
            "revolutions (double)",
            "double degrees",
            "revolutions-to-degrees 0.5 => 180",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Revolution_(angle)",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "wheel rotation")]
        public static double RevolutionsToDegrees(double revolutions)
        {
            InputGuard.NotNaN(revolutions, nameof(revolutions));
            return revolutions * 360.0;
        }

        /// <summary>
        /// Converts revolutions to gradians, as the fork's <c>MathUtil.RevolutionsToGradians(float)</c> does.
        /// </summary>
        /// <param name="revolutions">The number of full turns.</param>
        /// <returns>The angle in gradians, where a full turn is 400.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>Half a turn: <c>RevolutionsToGradians(0.5)</c> returns 200.</example>
        [Algorithm(
            "revolutions-to-gradians",
            "Convert revolutions to gradians: surveying and land measurement.",
            "revolutions (double)",
            "double gradians",
            "revolutions-to-gradians 0.5 => 200",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Revolution_(angle)",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "surveying instrument")]
        public static double RevolutionsToGradians(double revolutions)
        {
            InputGuard.NotNaN(revolutions, nameof(revolutions));
            return revolutions * 400.0;
        }

        /// <summary>
        /// Converts revolutions to radians, as the fork's <c>MathUtil.RevolutionsToRadians(float)</c> does.
        /// </summary>
        /// <param name="revolutions">The number of full turns.</param>
        /// <returns>The angle in radians.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The angle is NaN.</exception>
        /// <example>Half a turn: <c>RevolutionsToRadians(0.5)</c> returns 3.141592653589793.</example>
        [Algorithm(
            "revolutions-to-radians",
            "Convert revolutions to radians: turns of a wheel, a motor or a spinner.",
            "revolutions (double)",
            "double radians",
            "revolutions-to-radians 0.5 => 3.141592653589793",
            "angle-conversion",
            "https://en.wikipedia.org/wiki/Revolution_(angle)",
            "Exact unit conversion; no angular tolerance or wrap is applied.",
            Evidence.Proven,
            "motor rotation")]
        public static double RevolutionsToRadians(double revolutions)
        {
            InputGuard.NotNaN(revolutions, nameof(revolutions));
            return revolutions * TwoPi;
        }
    }
}
