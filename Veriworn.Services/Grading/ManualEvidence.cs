namespace Veriworn.Services.Grading;

/// <summary>
/// Something the examiner adds to the report of a shirt graded by hand: a photo (<see cref="FileId"/>, a stored file of
/// the shirt) or a web link (<see cref="Url"/>), with a few words on what it shows. Printed in the order given.
/// </summary>
public sealed record ManualEvidence(int? FileId = null, string? Url = null, string? Caption = null);
