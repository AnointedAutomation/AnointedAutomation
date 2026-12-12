// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// The CSV text of each Google Ads report to read, one report of each kind. A report added twice is refused, because
    /// two files of one kind would be ambiguous.
    /// </summary>
    public sealed class ReportSet
    {
        private readonly Dictionary<ReportType, string> _reports = new Dictionary<ReportType, string>();

        /// <summary>The reports added so far, keyed by type.</summary>
        internal IReadOnlyDictionary<ReportType, string> Reports
        {
            get { return _reports; }
        }

        /// <summary>Adds the CSV text of one report.</summary>
        /// <param name="report">The report. <see cref="ReportType.None"/> is rejected.</param>
        /// <param name="csvText">The file text. Not null.</param>
        /// <exception cref="ArgumentException">The report is <see cref="ReportType.None"/>, or the report is already in the set.</exception>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public void Add(ReportType report, string csvText)
        {
            if (report == ReportType.None)
            {
                throw new ArgumentException("A report set needs a report other than None.", nameof(report));
            }
            if (csvText == null)
            {
                throw new ArgumentNullException(nameof(csvText));
            }
            if (_reports.ContainsKey(report))
            {
                throw new ArgumentException("The " + report.ToString() + " report is already in the set.", nameof(report));
            }

            _reports.Add(report, csvText);
        }

        /// <summary>Reads one report from a UTF-8 stream, honoring a byte order mark, and adds it.</summary>
        /// <param name="report">The report. <see cref="ReportType.None"/> is rejected.</param>
        /// <param name="utf8Csv">The stream to read. Not null.</param>
        /// <exception cref="ArgumentException">The report is <see cref="ReportType.None"/>, or the report is already in the set.</exception>
        /// <exception cref="ArgumentNullException">The stream is null.</exception>
        public void Add(ReportType report, Stream utf8Csv)
        {
            if (report == ReportType.None)
            {
                throw new ArgumentException("A report set needs a report other than None.", nameof(report));
            }
            if (utf8Csv == null)
            {
                throw new ArgumentNullException(nameof(utf8Csv));
            }

            using (StreamReader reader = new StreamReader(utf8Csv, Encoding.UTF8, true))
            {
                Add(report, reader.ReadToEnd());
            }
        }
    }
}
