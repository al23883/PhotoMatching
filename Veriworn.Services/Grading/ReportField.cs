using System.Text.RegularExpressions;

namespace Veriworn.Services.Grading;

/// <summary>One line of the page 1 summary box: always present, never blank (unknown answers read "Not confirmed").</summary>
public sealed record ReportField(string Label, string Value);
