// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// The diagnostic ids of the freestanding validator.
    /// </summary>
    public static class FreestandingDiagnosticIds
    {
        /// <summary>Implicit allocation.</summary>
        public const string Allocation = "AA2005";

        /// <summary>Boxing or conversion to object or interface.</summary>
        public const string Boxing = "AA2001";

        /// <summary>Entry point count or signature error.</summary>
        public const string EntryPoint = "AA2011";

        /// <summary>Unapproved external call.</summary>
        public const string ExternalCall = "AA2006";

        /// <summary>Lambda, anonymous method, local function capture or delegate.</summary>
        public const string Lambda = "AA2002";

        /// <summary>Ownership validation error or suppressed ownership diagnostic.</summary>
        public const string Ownership = "AA2010";

        /// <summary>More than 6 parameters.</summary>
        public const string ParameterCount = "AA2009";

        /// <summary>Reflection, typeof, GetType or dynamic.</summary>
        public const string Reflection = "AA2004";

        /// <summary>Unsupported statement or expression.</summary>
        public const string Statement = "AA2008";

        /// <summary>Static constructor or non-constant static field initializer.</summary>
        public const string StaticInitializer = "AA2013";

        /// <summary>Throw, try, catch, finally, using or lock.</summary>
        public const string Throw = "AA2003";

        /// <summary>Unsupported type.</summary>
        public const string Type = "AA2007";

        /// <summary>Virtual, abstract, interface or delegate invocation.</summary>
        public const string VirtualCall = "AA2012";
    }
}
