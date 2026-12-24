using System.ComponentModel.DataAnnotations;

namespace Workspace.Backend.Dtos.LanguageExam;

/// <summary>
/// Shared payload for creating and updating a language exam.
/// The student is either an existing one (<see cref="StudentId"/>) or a new one
/// (<see cref="FirstName"/> + <see cref="LastName"/>); the class is the student's class at the time of the exam.
/// </summary>
public abstract class LanguageExamWriteRequestDto : IValidatableObject
{
  /// <summary>Existing student. Leave empty to create a new student from the name fields.</summary>
  public int? StudentId { get; set; }

  [MaxLength(100)]
  public string? FirstName { get; set; }

  [MaxLength(100)]
  public string? LastName { get; set; }

  [Required(ErrorMessage = "Évfolyam megadása kötelező")]
  [Range(1, 12, ErrorMessage = "Az évfolyam 1 és 12 között lehet")]
  public int ClassYear { get; set; }

  [Required(ErrorMessage = "Osztály megadása kötelező")]
  [StringLength(1, MinimumLength = 1, ErrorMessage = "Az osztály egyetlen betű")]
  public string ClassLetter { get; set; } = string.Empty;

  [Required(ErrorMessage = "Nyelv megadása kötelező")]
  public string Language { get; set; } = string.Empty;

  [Required(ErrorMessage = "Szint megadása kötelező")]
  public string Level { get; set; } = string.Empty;

  [Required(ErrorMessage = "Típus megadása kötelező")]
  public string Type { get; set; } = string.Empty;

  /// <summary>Id from the teacher list.</summary>
  [Range(1, int.MaxValue, ErrorMessage = "Tanár megadása kötelező")]
  public int TeacherId { get; set; }

  [Required(ErrorMessage = "Dátum megadása kötelező")]
  public DateOnly Date { get; set; }

  [Required(ErrorMessage = "Vizsgaszervező megadása kötelező")]
  public string ExamBody { get; set; } = string.Empty;

  public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
  {
    var hasName = !string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastName);

    if (StudentId.HasValue == hasName)
    {
      yield return new ValidationResult(
        "Adjon meg egy meglévő tanulót (studentId) vagy egy új tanuló nevét (firstName, lastName), de ne mindkettőt",
        new[] { nameof(StudentId), nameof(FirstName), nameof(LastName) });
    }
  }
}
