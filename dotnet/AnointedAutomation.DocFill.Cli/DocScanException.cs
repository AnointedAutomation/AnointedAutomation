// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// A scan that cannot give a complete answer: a bad path, a project that does not load, or a timeout.
    /// </summary>
    public sealed class DocScanException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocScanException"/> class.
        /// </summary>
        /// <param name="message">What failed, naming the path.</param>
        public DocScanException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DocScanException"/> class.
        /// </summary>
        /// <param name="message">What failed, naming the path.</param>
        /// <param name="innerException">The cause.</param>
        public DocScanException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
