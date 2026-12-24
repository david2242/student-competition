using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.Reference;
using Workspace.Backend.Exceptions;
using Workspace.Backend.Models;

namespace Workspace.Backend.Services.ReferenceListService;

public abstract class ReferenceListService<T> : IReferenceListService<T> where T : ReferenceItem, new()
{
  private readonly DataContext _context;
  private readonly IMapper _mapper;

  protected ReferenceListService(DataContext context, IMapper mapper)
  {
    _context = context;
    _mapper = mapper;
  }

  /// <summary>The item's name in messages, lower case: "tantárgy", "tanár".</summary>
  protected abstract string Label { get; }

  private DbSet<T> Items => _context.Set<T>();

  public async Task<List<ReferenceItemDto>> GetAllAsync(bool includeArchived)
  {
    var items = await Items
      .Where(i => includeArchived || !i.IsArchived)
      .ToListAsync();

    return items
      .OrderBy(i => i.Name, ReferenceItemRules.NameComparer)
      .Select(i => _mapper.Map<ReferenceItemDto>(i))
      .ToList();
  }

  public async Task<ReferenceItemDto> AddAsync(string name)
  {
    var normalized = await RequireUniqueNameAsync(name, exceptId: null);

    var item = new T { Name = normalized };
    Items.Add(item);
    await _context.SaveChangesAsync();

    return _mapper.Map<ReferenceItemDto>(item);
  }

  public async Task<ReferenceItemDto> RenameAsync(int id, string name)
  {
    var item = await FindAsync(id);
    item.Name = await RequireUniqueNameAsync(name, exceptId: id);
    await _context.SaveChangesAsync();

    return _mapper.Map<ReferenceItemDto>(item);
  }

  public async Task<ReferenceItemDto> SetArchivedAsync(int id, bool archived)
  {
    var item = await FindAsync(id);
    item.IsArchived = archived;
    await _context.SaveChangesAsync();

    return _mapper.Map<ReferenceItemDto>(item);
  }

  public async Task<List<T>> ResolveForSaveAsync(IEnumerable<int> ids, IEnumerable<int> alreadyOnRecord)
  {
    var wanted = ids.Distinct().ToList();
    var found = await Items.Where(i => wanted.Contains(i.Id)).ToListAsync();

    var missing = wanted.Except(found.Select(i => i.Id)).ToList();
    if (missing.Count > 0)
      throw new ValidationException($"Ismeretlen {Label} (azonosító: {string.Join(", ", missing)})");

    var keep = alreadyOnRecord.ToHashSet();
    var newlyArchived = found.Where(i => i.IsArchived && !keep.Contains(i.Id)).ToList();
    if (newlyArchived.Count > 0)
      throw new ValidationException(
        $"Archivált {Label} nem választható: {string.Join(", ", newlyArchived.Select(i => i.Name))}");

    return wanted.Select(id => found.Single(i => i.Id == id)).ToList();
  }

  private async Task<T> FindAsync(int id) =>
    await Items.FirstOrDefaultAsync(i => i.Id == id)
      ?? throw new NotFoundException($"Nincs ilyen {Label} (azonosító: {id})");

  private async Task<string> RequireUniqueNameAsync(string name, int? exceptId)
  {
    var normalized = ReferenceItemRules.NormalizeName(name);
    if (normalized.Length == 0)
      throw new ValidationException("A név megadása kötelező");

    var lower = normalized.ToLower();
    var taken = await Items.AnyAsync(i => i.Id != exceptId && i.Name.ToLower() == lower);
    if (taken)
      throw new ValidationException($"Már van ilyen nevű {Label}: {normalized}");

    return normalized;
  }
}

public class SubjectListService : ReferenceListService<Subject>
{
  public SubjectListService(DataContext context, IMapper mapper) : base(context, mapper) { }
  protected override string Label => "tantárgy";
}

public class TeacherListService : ReferenceListService<Teacher>
{
  public TeacherListService(DataContext context, IMapper mapper) : base(context, mapper) { }
  protected override string Label => "tanár";
}
