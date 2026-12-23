using System.Globalization;
using System.Text.RegularExpressions;

namespace Workspace.Backend.Models;

public static class ReferenceItemRules
{
  public const int MaxNameLength = 200;

  /// <summary>Hungarian alphabetical order (Á after A, Ö after O), the order every list is shown in.</summary>
  public static readonly StringComparer NameComparer =
    StringComparer.Create(CultureInfo.GetCultureInfo("hu-HU"), ignoreCase: true);

  /// <summary>Trims and collapses inner whitespace, so "Kiss  Anna " and "Kiss Anna" are one name.</summary>
  public static string NormalizeName(string name) =>
    Regex.Replace(name ?? string.Empty, @"\s+", " ").Trim();
}

/// <summary>
/// An entry of an admin-managed list (subjects, teachers). Records refer to it by id, so a rename
/// shows everywhere. It is never deleted: archiving hides it from pickers but keeps it on old records.
/// </summary>
public abstract class ReferenceItem
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
  public bool IsArchived { get; set; }
}

public class Subject : ReferenceItem
{
  public ICollection<Competition> Competitions { get; set; } = new List<Competition>();
}

public class Teacher : ReferenceItem
{
  public ICollection<Competition> Competitions { get; set; } = new List<Competition>();
  public ICollection<LanguageExam> LanguageExams { get; set; } = new List<LanguageExam>();
}
