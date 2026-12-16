using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

/// <summary>
/// The shirt grading scale (v2): Authentic, 8 Issued, 9 Matched, 10 Proven and 10★ Iconic. The higher the number, the
/// stronger the proof the shirt was used in a game. Only passing shirts are graded: a shirt that fails gets no grade.
/// The numbers are what is stored, and match the old 1 to 10★ scale where a grade kept its place (4, 8, 9, 10, 10★),
/// so grades saved before the change still read as the nearest grade on the new scale.
/// </summary>
public enum Grade { Authentic = 4, Issued = 8, Matched = 9, Proven = 10, Iconic = 11 }
