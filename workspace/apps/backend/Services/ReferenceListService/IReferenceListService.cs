using Workspace.Backend.Dtos.Reference;
using Workspace.Backend.Models;

namespace Workspace.Backend.Services.ReferenceListService;

/// <summary>An admin-managed list (subjects or teachers): items are added, renamed, archived and restored, never deleted.</summary>
public interface IReferenceListService<T> where T : ReferenceItem
{
  /// <summary>The list in Hungarian alphabetical order; archived items only when asked for.</summary>
  Task<List<ReferenceItemDto>> GetAllAsync(bool includeArchived);

  Task<ReferenceItemDto> AddAsync(string name);

  Task<ReferenceItemDto> RenameAsync(int id, string name);

  Task<ReferenceItemDto> SetArchivedAsync(int id, bool archived);

  /// <summary>
  /// The items a record is about to be saved with. Every id must exist and be active, except an archived
  /// item that was already on the record before this save (<paramref name="alreadyOnRecord"/>): it may stay.
  /// </summary>
  /// <exception cref="Exceptions.ValidationException">An id is unknown, or an archived item is newly chosen.</exception>
  Task<List<T>> ResolveForSaveAsync(IEnumerable<int> ids, IEnumerable<int> alreadyOnRecord);
}
