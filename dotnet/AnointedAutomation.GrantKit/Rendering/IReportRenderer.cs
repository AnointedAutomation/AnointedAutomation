// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// Writes a <see cref="MappedReport"/> for a person to read or paste into a form. The template is passed in
    /// because the report holds field ids, not the funder's labels and order. The output is the same bytes on every
    /// run for the same inputs.
    /// </summary>
    public interface IReportRenderer
    {
        /// <summary>Renders the report.</summary>
        /// <param name="template">The template the report was made from. Not null.</param>
        /// <param name="report">The mapped report. Not null, and its template id must match the template.</param>
        /// <returns>The rendered text, with LF line endings and one trailing newline.</returns>
        /// <exception cref="System.ArgumentNullException">The template or the report is null.</exception>
        /// <exception cref="System.ArgumentException">The report names another template, or a field the template does not have.</exception>
        string Render(ReportTemplate template, MappedReport report);
    }
}
