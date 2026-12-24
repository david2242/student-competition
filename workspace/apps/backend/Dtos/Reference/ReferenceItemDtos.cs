using System.ComponentModel.DataAnnotations;
using Workspace.Backend.Models;

namespace Workspace.Backend.Dtos.Reference;

/// <summary>A subject or a teacher as the client sees it.</summary>
public class ReferenceItemDto
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
  public bool IsArchived { get; set; }
}

/// <summary>Body of a create or rename request.</summary>
public class ReferenceItemWriteDto
{
  [Required(ErrorMessage = "A név megadása kötelező")]
  [MaxLength(ReferenceItemRules.MaxNameLength, ErrorMessage = "A név legfeljebb 200 karakter lehet")]
  public string Name { get; set; } = string.Empty;
}
