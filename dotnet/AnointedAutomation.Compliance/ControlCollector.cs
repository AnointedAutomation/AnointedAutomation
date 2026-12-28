// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    internal abstract class ControlCollector : IComplianceCollector
    {
        public abstract string ControlId { get; }

        protected abstract string Title { get; }

        /// <summary>
        /// Runs the control over the checkout.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The control result, with its id and catalog title already set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public ControlResult Collect(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ControlResult result = new ControlResult
            {
                ControlId = ControlId,
                Title = Title
            };

            CollectCore(result);
            return result;
        }

        protected abstract void CollectCore(ControlResult result);
    }

}
