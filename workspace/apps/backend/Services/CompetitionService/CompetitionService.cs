using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.Competition;
using Workspace.Backend.Models;
using Workspace.Backend.Services;
using Workspace.Backend.Services.ReferenceListService;
using Workspace.Backend.Utils;

namespace Workspace.Backend.Services.CompetitionService;

public class CompetitionService : ICompetitionService
{
  private readonly IMapper _mapper;
  private readonly DataContext _context;
  private readonly UserManager<IdentityUser> _userManager;
  private readonly IHttpContextAccessor _httpContextAccessor;
  private readonly IReferenceListService<Subject> _subjects;
  private readonly IReferenceListService<Teacher> _teachers;
  
  private async Task<Student> FindOrCreateStudentAsync(ParticipantDto participantDto)
  {
    if (participantDto.StudentId.HasValue)
    {
      var student = _context.Students.Local.FirstOrDefault(s => s.Id == participantDto.StudentId.Value)
        ?? await _context.Students.FirstOrDefaultAsync(s => s.Id == participantDto.StudentId.Value);

      return student ?? throw new KeyNotFoundException($"Student with ID {participantDto.StudentId} not found");
    }
    
    // Check if a student with the same name is already being tracked
    var existingStudent = _context.ChangeTracker.Entries<Student>()
      .FirstOrDefault(e => 
        e.Entity.FirstName.Equals(participantDto.FirstName!.Trim(), StringComparison.OrdinalIgnoreCase) &&
        e.Entity.LastName.Equals(participantDto.LastName!.Trim(), StringComparison.OrdinalIgnoreCase))
      ?.Entity;
      
    if (existingStudent != null)
    {
      return existingStudent;
    }
    
    var newStudent = new Student
    {
      FirstName = participantDto.FirstName!.Trim(),
      LastName = participantDto.LastName!.Trim()
    };
    
    _context.Students.Add(newStudent);
    await _context.SaveChangesAsync();
    
    return newStudent;
  }

  public CompetitionService(
    IMapper mapper,
    DataContext context,
    UserManager<IdentityUser> userManager,
    IHttpContextAccessor httpContextAccessor,
    IReferenceListService<Subject> subjects,
    IReferenceListService<Teacher> teachers)
  {
    _mapper = mapper;
    _context = context;
    _userManager = userManager;
    _httpContextAccessor = httpContextAccessor;
    _subjects = subjects;
    _teachers = teachers;
  }

  private string? GetCurrentUserId()
  {
    return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
  }

  private async Task<bool> IsUserInRoleAsync(string userId, string role)
  {
    if (string.IsNullOrEmpty(userId)) return false;
    
    var user = await _userManager.FindByIdAsync(userId);
    return user != null && await _userManager.IsInRoleAsync(user, role);
  }

  private async Task<bool> HasPermissionToModifyCompetition(int competitionId, string userId)
  {
    if (string.IsNullOrEmpty(userId)) return false;
    if (await IsUserInRoleAsync(userId, "admin")) return true;
    if (!await IsUserInRoleAsync(userId, "contributor")) return false;

    var competition = await _context.Competitions
      .AsNoTracking()
      .FirstOrDefaultAsync(c => c.Id == competitionId);

    return competition?.CreatorId == userId;
  }
  
  private async Task ValidateUserPermissions(string userId, bool requireAdmin = false)
  {
    if (string.IsNullOrEmpty(userId))
    {
      throw new UnauthorizedAccessException("User not authenticated");
    }

    var user = await _userManager.FindByIdAsync(userId) ?? 
      throw new UnauthorizedAccessException("User not found");

    var isAdmin = await _userManager.IsInRoleAsync(user, "admin");
    var isContributor = await _userManager.IsInRoleAsync(user, "contributor");

    if (requireAdmin && !isAdmin)
    {
      throw new UnauthorizedAccessException("Admin privileges required");
    }

    if (!isAdmin && !isContributor)
    {
      throw new UnauthorizedAccessException("Insufficient permissions");
    }
  }

  private static IQueryable<Competition> CompetitionIncludes(IQueryable<Competition> query)
  {
    return query
      .Include(c => c.CompetitionParticipants)
        .ThenInclude(cp => cp.Student)
      .Include(c => c.Subjects)
      .Include(c => c.Teachers)
      .Include(c => c.Creator);
  }

  public async Task<List<GetCompetitionResponseDto>> GetAll()
  {
    var competitions = await CompetitionIncludes(_context.Competitions)
      .ToListAsync();

    return competitions
      .Select(c => _mapper.Map<GetCompetitionResponseDto>(c))
      .ToList();
  }

  public async Task<GetCompetitionResponseDto> GetSingle(int id)
  {
    var competition = await CompetitionIncludes(_context.Competitions)
      .FirstOrDefaultAsync(x => x.Id == id);

    if (competition == null)
    {
      throw new KeyNotFoundException($"Competition with ID {id} not found");
    }

    var result = _mapper.Map<GetCompetitionResponseDto>(competition);
    if (result == null)
    {
      throw new InvalidOperationException($"Failed to map competition with ID {id} to DTO");
    }
    return result;
  }

  public async Task<List<GetCompetitionResponseDto>> AddCompetition(AddCompetitionRequestDto newCompetition, string currentUserId)
  {
    await ValidateUserPermissions(currentUserId);

    var isAdmin = await IsUserInRoleAsync(currentUserId, "admin");
    if (!isAdmin && !SchoolYearHelper.IsCurrentSchoolYear(newCompetition.Date))
      throw new UnauthorizedAccessException("Csak az aktuális tanévbe rögzíthet versenyt");

    // Outside the try: a validation error must reach the client as 400, not be wrapped into a 500.
    var subjects = await _subjects.ResolveForSaveAsync(newCompetition.SubjectIds, alreadyOnRecord: []);
    var teachers = await _teachers.ResolveForSaveAsync(newCompetition.TeacherIds, alreadyOnRecord: []);

    using var transaction = await _context.Database.BeginTransactionAsync();
    try
    {
      // Create and save the competition
      var competition = _mapper.Map<Competition>(newCompetition);
      competition.Subjects = subjects;
      competition.Teachers = teachers;
      competition.Created = DateTime.UtcNow;
      competition.UpdatedAt = DateTime.UtcNow;
      competition.CreatorId = currentUserId;
      competition.Forms = newCompetition.Forms?.ToArray() ?? Array.Empty<string>();
      
      _context.Competitions.Add(competition);
      await _context.SaveChangesAsync();

      // Add participants if any
      if (newCompetition.Participants?.Any() == true)
      {
        foreach (var participantDto in newCompetition.Participants)
        {
          var student = await FindOrCreateStudentAsync(participantDto);
          
          var schoolYear = SchoolYearHelper.GetSchoolYear(competition.Date.ToDateTime(TimeOnly.MinValue));
          
          var participant = new CompetitionParticipant(
            competitionId: competition.Id,
            studentId: student.Id,
            classYear: participantDto.ClassYear,
            classLetter: participantDto.ClassLetter,
            schoolYear: schoolYear
          )
          {
            UpdatedAt = DateTime.UtcNow
          };
          
          _context.CompetitionParticipants.Add(participant);
          
          // Update the DTO with the calculated school year for the response
          participantDto.SchoolYear = schoolYear;
        }
        
        await _context.SaveChangesAsync();
      }

      await transaction.CommitAsync();

      // Return all competitions
      var allCompetitions = await CompetitionIncludes(_context.Competitions)
        .ToListAsync();

      return allCompetitions
        .Select(c => _mapper.Map<GetCompetitionResponseDto>(c))
        .ToList();
    }
    catch (DbUpdateException dbEx)
    {
      await transaction.RollbackAsync();
      var errorMessage = dbEx.InnerException?.Message ?? dbEx.Message;
      throw new Exception($"Database error: {errorMessage}", dbEx);
    }
    catch (Exception ex)
    {
      await transaction.RollbackAsync();
      throw new Exception($"An error occurred while adding competition: {ex.Message}", ex);
    }
  }

  public async Task<GetCompetitionResponseDto> UpdateCompetition(int id, UpdateCompetitionRequestDto updatedCompetition, string currentUserId)
  {
    if (updatedCompetition == null)
    {
      throw new ArgumentNullException(nameof(updatedCompetition));
    }
    
    var competition = await _context.Competitions
      .Include(c => c.CompetitionParticipants)
      .Include(c => c.Subjects)
      .Include(c => c.Teachers)
      .FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException($"Competition with ID {id} not found");

    // Check permissions
    var isAdmin = await IsUserInRoleAsync(currentUserId, "admin");
    if (competition.CreatorId != currentUserId && !isAdmin)
    {
      throw new UnauthorizedAccessException("You can only update competitions you created");
    }

    if (!isAdmin && !SchoolYearHelper.IsCurrentSchoolYear(competition.Date))
      throw new UnauthorizedAccessException("Csak az aktuális tanév versenyeit módosíthatja");

    if (!isAdmin && !SchoolYearHelper.IsCurrentSchoolYear(updatedCompetition.Date))
      throw new UnauthorizedAccessException("A verseny dátuma csak az aktuális tanévbe eshet");

    // An archived subject or teacher already on the competition may stay; outside the try, see AddCompetition.
    var subjects = await _subjects.ResolveForSaveAsync(updatedCompetition.SubjectIds, competition.Subjects.Select(s => s.Id));
    var teachers = await _teachers.ResolveForSaveAsync(updatedCompetition.TeacherIds, competition.Teachers.Select(t => t.Id));

    using var transaction = await _context.Database.BeginTransactionAsync();
    try
    {
      _mapper.Map(updatedCompetition, competition);
      competition.UpdatedAt = DateTime.UtcNow;

      competition.Subjects.Clear();
      foreach (var subject in subjects) competition.Subjects.Add(subject);
      competition.Teachers.Clear();
      foreach (var teacher in teachers) competition.Teachers.Add(teacher);

      // Update participants
      _context.CompetitionParticipants.RemoveRange(competition.CompetitionParticipants);
      
      if (updatedCompetition.Participants?.Any() == true)
      {
        foreach (var participantDto in updatedCompetition.Participants)
        {
          var student = await FindOrCreateStudentAsync(participantDto);
          
          var schoolYear = SchoolYearHelper.GetSchoolYear(updatedCompetition.Date.ToDateTime(TimeOnly.MinValue));
          
          var participant = new CompetitionParticipant(
            competitionId: competition.Id,
            studentId: student.Id,
            classYear: participantDto.ClassYear,
            classLetter: participantDto.ClassLetter,
            schoolYear: schoolYear
          )
          {
            UpdatedAt = DateTime.UtcNow
          };
          
          _context.CompetitionParticipants.Add(participant);
        }
      }

      
      competition.Forms = updatedCompetition.Forms?.ToArray() ?? Array.Empty<string>();
      await _context.SaveChangesAsync();
      await transaction.CommitAsync();

      // Reload the competition with all includes
      var updatedCompetitionResult = await CompetitionIncludes(_context.Competitions)
        .FirstOrDefaultAsync(c => c.Id == id) ?? 
        throw new KeyNotFoundException($"Competition with ID {id} not found after update");

      return _mapper.Map<GetCompetitionResponseDto>(updatedCompetitionResult);
    }
    catch (Exception ex)
    {
      await transaction.RollbackAsync();
      throw new Exception($"Failed to update competition: {ex.Message}", ex);
    }
  }

  public async Task<List<GetCompetitionResponseDto>> SearchCompetitionsAsync(CompetitionSearchRequestDto request)
  {
    IQueryable<Competition> query = CompetitionIncludes(_context.Competitions);

    if (!string.IsNullOrWhiteSpace(request.Name))
      query = query.Where(c => c.Name.ToLower().Contains(request.Name.ToLower()));

    if (!string.IsNullOrWhiteSpace(request.Level))
      query = query.Where(c => c.Level.ToLower() == request.Level.ToLower());

    if (!string.IsNullOrWhiteSpace(request.Round))
      query = query.Where(c => c.Round.ToLower() == request.Round.ToLower());

    if (request.DateFrom.HasValue)
      query = query.Where(c => c.Date >= request.DateFrom.Value);

    if (request.DateTo.HasValue)
      query = query.Where(c => c.Date <= request.DateTo.Value);

    if (request.StudentId.HasValue)
      query = query.Where(c => c.CompetitionParticipants.Any(p => p.StudentId == request.StudentId.Value));

    if (!string.IsNullOrWhiteSpace(request.StudentName))
    {
      var lower = request.StudentName.ToLower();
      query = query.Where(c => c.CompetitionParticipants.Any(p =>
        p.Student.FirstName.ToLower().Contains(lower) ||
        p.Student.LastName.ToLower().Contains(lower)));
    }

    if (request.NextRound.HasValue)
      query = query.Where(c => c.Result.NextRound == request.NextRound.Value);

    if (request.HasResult == true)
      query = query.Where(c =>
        c.Result.Position != null ||
        c.Result.SpecialPrize ||
        c.Result.Compliment ||
        c.Result.NextRound);

    if (request.IsOktv == true)
      query = query.Where(c => c.Round.StartsWith("OKTV"));

    if (request.SubjectId.HasValue)
      query = query.Where(c => c.Subjects.Any(s => s.Id == request.SubjectId.Value));

    if (request.TeacherId.HasValue)
      query = query.Where(c => c.Teachers.Any(t => t.Id == request.TeacherId.Value));

    var competitions = await query
      .OrderByDescending(c => c.Date)
      .ToListAsync();

    return competitions
      .Select(c => _mapper.Map<GetCompetitionResponseDto>(c))
      .ToList();
  }

  public async Task<List<GetCompetitionResponseDto>> DeleteCompetition(int id, string currentUserId)
  {
    var isAdmin = await IsUserInRoleAsync(currentUserId, "admin");
    
    var competition = await _context.Competitions
      .Include(c => c.CompetitionParticipants)
      .FirstOrDefaultAsync(x => x.Id == id) ?? 
      throw new KeyNotFoundException($"Competition with ID {id} not found");

    // Only allow admins or the creator to delete the competition
    if (competition.CreatorId != currentUserId && !isAdmin)
    {
      throw new UnauthorizedAccessException("You can only delete competitions you created");
    }

    if (!isAdmin && !SchoolYearHelper.IsCurrentSchoolYear(competition.Date))
      throw new UnauthorizedAccessException("Csak az aktuális tanév versenyeit törölheti");

    using var transaction = await _context.Database.BeginTransactionAsync();
    try
    {
      // Remove all related competition participants
      _context.CompetitionParticipants.RemoveRange(competition.CompetitionParticipants);
      
      // Remove the competition
      _context.Competitions.Remove(competition);
      
      await _context.SaveChangesAsync();
      await transaction.CommitAsync();

      // Return the updated list of competitions
      return await GetAll();
    }
    catch (Exception ex)
    {
      await transaction.RollbackAsync();
      throw new Exception($"Failed to delete competition: {ex.Message}", ex);
    }
  }
}
