using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.Student;
using Workspace.Backend.Exceptions;
using Workspace.Backend.Services.StudentService;
using Workspace.Backend.Services;
using AutoMapper;

namespace Workspace.Backend.Services.StudentService;

public class StudentService : IStudentService
{
    private readonly DataContext _context;
    private readonly IMapper _mapper;
    private const int DefaultSearchLimit = 5;
    private readonly ILogger<StudentService> _logger;

    public StudentService(DataContext context, IMapper mapper, ILogger<StudentService> logger)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<StudentSearchResponseDto> SearchStudentsAsync(StudentSearchRequestDto searchRequest)
    {
        if (searchRequest == null)
            throw new ArgumentNullException(nameof(searchRequest));

        var query = _context.Students.AsQueryable();
        var searchQuery = searchRequest.Query.Trim();

        var searchTerms = searchQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (searchTerms.Length > 0)
        {
            foreach (var term in searchTerms)
            {
                var term1 = term.ToLower();
                query = query.Where(s =>
                    s.FirstName.ToLower().Contains(term1) ||
                    s.LastName.ToLower().Contains(term1));
            }
        }

        // Class filters match the student's class on either a competition participation or a language exam.
        if (searchRequest.ClassYear.HasValue)
        {
            var classYear = searchRequest.ClassYear.Value;
            query = query.Where(s =>
                s.CompetitionParticipants.Any(cp => cp.ClassYear == classYear) ||
                s.LanguageExams.Any(e => e.ClassYear == classYear));
        }

        if (!string.IsNullOrWhiteSpace(searchRequest.ClassLetter))
        {
            var classLetter = searchRequest.ClassLetter.Trim().ToUpper();
            query = query.Where(s =>
                s.CompetitionParticipants.Any(cp => cp.ClassLetter.ToUpper() == classLetter) ||
                s.LanguageExams.Any(e => e.ClassLetter != null && e.ClassLetter.ToUpper() == classLetter));
        }

        if (searchRequest.SchoolYear.HasValue)
        {
            var schoolYear = searchRequest.SchoolYear.Value;
            var schoolYearStart = new DateOnly(schoolYear, 9, 1);
            var nextSchoolYearStart = new DateOnly(schoolYear + 1, 9, 1);
            query = query.Where(s =>
                s.CompetitionParticipants.Any(cp => cp.SchoolYear == schoolYear) ||
                s.LanguageExams.Any(e => e.Date >= schoolYearStart && e.Date < nextSchoolYearStart));
        }

        var totalCount = await query.CountAsync();

        // Loaded rather than projected: the current class is picked from two collections
        // (see StudentClassHistory), which is done in memory on the small result page.
        var students = await query
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Take(searchRequest.Limit > 0 ? searchRequest.Limit : DefaultSearchLimit)
            .Include(s => s.CompetitionParticipants).ThenInclude(cp => cp.Competition)
            .Include(s => s.LanguageExams)
            .AsNoTracking()
            .AsSplitQuery()
            .ToListAsync();

        var results = _mapper.Map<List<StudentSearchResultDto>>(students);

        try
        {
            return new StudentSearchResponseDto
            {
                Results = results,
                TotalCount = totalCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for students");
            throw;
        }
    }
}
