namespace Veriworn.Services.Grading;

/// <summary>
/// One row of the physical inspection, as the examiner recorded it: what was checked ("Wash and size labels"), the
/// result in a word or two ("Correct", "Match wear") and what was found ("Adidas codes match the 2025/26 player shirt").
/// <see cref="Ok"/> false marks a result that counts against the shirt.
/// </summary>
public sealed record InspectionCheck(string Check, string Result, string? Found = null, bool Ok = true);
