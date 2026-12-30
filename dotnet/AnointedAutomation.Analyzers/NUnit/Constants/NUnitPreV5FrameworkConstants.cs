// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Constants/NUnitPreV5FrameworkConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.Constants
{
    /// <summary>
    /// String constants for relevant NUnit concepts (classes, fields, properties etc.)
    /// so that we do not need have a dependency on NUnit from the analyzer project.
    /// These are constants for NUnit v3 and v4 but were removed from v5.
    /// </summary>
    internal abstract class NUnitPreV5FrameworkConstants
    {
        public const string FullNameOfSameAsConstraint = "NUnit.Framework.Constraints.SameAsConstraint";

        public const string FullNameOfActualValueDelegate = "NUnit.Framework.Constraints.ActualValueDelegate`1";
        public const string FullNameOfTestDelegate = "NUnit.Framework.TestDelegate";
        public const string FullNameOfAsyncTestDelegate = "NUnit.Framework.AsyncTestDelegate";
    }
}
