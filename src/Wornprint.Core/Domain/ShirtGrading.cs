using System.Text.Json.Serialization;

namespace Wornprint.Core.Domain;

/// <summary>
/// The examiner's fixed grading answers for one shirt (<see cref="Grading.GradingAnswers"/>, as JSON), and the grade
/// they last gave. The grade itself is always recalculated from the answers and the photo-match results
/// (<see cref="Grading.GradeEngine"/>); <see cref="Grade"/> and <see cref="NeedsReview"/> are kept only for lists.
/// </summary>
public class ShirtGrading
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public string AnswersJson { get; set; } = "{}";
    /// <summary>The run whose photos are graded. Null means the shirt's latest completed run.</summary>
    public int? RunId { get; set; }
    /// <summary>The grade at the last save (null when it couldn't be graded).</summary>
    public Grading.Grade? Grade { get; set; }
    public bool NeedsReview { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    /// <summary>Who last saved the answers (display name and email).</summary>
    public string? UpdatedBy { get; set; }
}
