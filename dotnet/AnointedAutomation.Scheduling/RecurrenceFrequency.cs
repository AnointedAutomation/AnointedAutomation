// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Scheduling
{
    /// <summary>
    /// How often a recurrence repeats: every day, every week or every calendar month.
    /// </summary>
    public enum RecurrenceFrequency
    {
        /// <summary>
        /// Not a valid frequency. <see cref="RecurrenceRule"/> rejects this value.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The occurrence repeats every N days.
        /// </summary>
        Daily = 1,

        /// <summary>
        /// The occurrence repeats every N weeks (seven days each).
        /// </summary>
        Weekly = 2,

        /// <summary>
        /// The occurrence repeats every N calendar months on the same day of the month.
        /// </summary>
        Monthly = 3
    }
}
