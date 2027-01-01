// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The configuration or cache file of <c>fill</c> cannot be used.
    /// </summary>
    public sealed class DocFillConfigException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocFillConfigException"/> class.
        /// </summary>
        /// <param name="message">What is wrong.</param>
        public DocFillConfigException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DocFillConfigException"/> class.
        /// </summary>
        /// <param name="message">What is wrong.</param>
        /// <param name="inner">The error that revealed it.</param>
        public DocFillConfigException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
