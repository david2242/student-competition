using Workspace.Backend.Models;
using Workspace.Backend.Utils;

namespace Workspace.Backend.Services.StudentService;

/// <summary>A student's class as recorded on a competition participation or a language exam.</summary>
public sealed record ClassAtTime(int ClassYear, string ClassLetter, int SchoolYear, DateOnly Date);

/// <summary>
/// Students are identified by name plus the class they were in at a given time, so the class
/// history is gathered from every record that stores it: competition participations and language exams.
/// </summary>
public static class StudentClassHistory
{
  /// <summary>
  /// The most recent recorded class, or null if none is known.
  /// Expects <see cref="Student.CompetitionParticipants"/> (with Competition) and <see cref="Student.LanguageExams"/> to be loaded.
  /// </summary>
  public static ClassAtTime? Latest(Student student)
  {
    var fromCompetitions = student.CompetitionParticipants.Select(cp =>
      new ClassAtTime(cp.ClassYear, cp.ClassLetter, cp.SchoolYear, cp.Competition?.Date ?? DateOnly.MinValue));

    var fromExams = student.LanguageExams
      .Where(e => e.ClassYear.HasValue && !string.IsNullOrEmpty(e.ClassLetter))
      .Select(e => new ClassAtTime(
        e.ClassYear!.Value,
        e.ClassLetter!,
        SchoolYearHelper.GetSchoolYear(e.Date.ToDateTime(TimeOnly.MinValue)),
        e.Date));

    return fromCompetitions.Concat(fromExams)
      .OrderByDescending(c => c.SchoolYear)
      .ThenByDescending(c => c.Date)
      .FirstOrDefault();
  }
}
