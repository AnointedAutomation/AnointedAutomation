// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// Starts building a pipeline of ordered processing stages.
    /// </summary>
    public static class Pipeline
    {
        /// <summary>
        /// Creates an empty builder whose input and current value type is <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The input type of the pipeline and the type carried through its first stage.</typeparam>
        /// <returns>A new builder with no stages.</returns>
        public static PipelineBuilder<T, T> Start<T>()
        {
            return new PipelineBuilder<T, T>(new List<StageEntry>().AsReadOnly());
        }
    }
}
