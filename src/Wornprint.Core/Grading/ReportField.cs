using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

/// <summary>One line of the page 1 summary box: always present, never blank (unknown answers read "Not confirmed").</summary>
public sealed record ReportField(string Label, string Value);
