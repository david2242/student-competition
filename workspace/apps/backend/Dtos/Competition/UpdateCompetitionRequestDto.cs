using Workspace.Backend.Dtos.Student;
using Workspace.Backend.Models;
using System.ComponentModel.DataAnnotations;

namespace Workspace.Backend.Dtos.Competition;

public class UpdateCompetitionRequestDto
{
  [Required(ErrorMessage = "Competition name is required")]
  public string Name { get; set; }
  
  [Required(ErrorMessage = "At least one participant is required")]
  public ICollection<ParticipantDto> Participants { get; set; }
  
  [Required(ErrorMessage = "Location is required")]
  public string Location { get; set; }
  
  /// <summary>Ids from the subject list; at least one.</summary>
  [Required(ErrorMessage = "Legalább egy tantárgy megadása kötelező")]
  [MinLength(1, ErrorMessage = "Legalább egy tantárgy megadása kötelező")]
  public ICollection<int> SubjectIds { get; set; }
  
  /// <summary>Ids from the teacher list; may be empty.</summary>
  public ICollection<int> TeacherIds { get; set; }
  
  [Required(ErrorMessage = "Date is required")]
  public DateOnly Date { get; set; }
  
  [Required(ErrorMessage = "Level is required")]
  [AllowedValues(Models.Level.Local, Models.Level.Regional, Models.Level.State, Models.Level.National,
    ErrorMessage = "Invalid level value. Allowed: LOCAL, REGIONAL, STATE, NATIONAL")]
  public string Level { get; set; }

  [Required(ErrorMessage = "Round is required")]
  [AllowedValues(Models.Round.School, Models.Round.Regional, Models.Round.State, Models.Round.National,
    Models.Round.OktvRoundOne, Models.Round.OktvRoundTwo, Models.Round.OktvFinal,
    ErrorMessage = "Invalid round value")]
  public string Round { get; set; }
  
  public ICollection<string> Forms { get; set; }
  
  [Required]
  public Result Result { get; set; }
  
  public string? Other { get; set; }

  public UpdateCompetitionRequestDto()
  {
    Name = string.Empty;
    Participants = new List<ParticipantDto>();
    Location = string.Empty;
    SubjectIds = new List<int>();
    TeacherIds = new List<int>();
    Date = new DateOnly();
    Level = Workspace.Backend.Models.Level.Local;
    Round = Workspace.Backend.Models.Round.School;
    Forms = new List<string>();
    Result = new Result();
  }
}
