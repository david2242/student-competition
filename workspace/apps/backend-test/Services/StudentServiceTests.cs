using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MockQueryable.Moq;
using Moq;
using NUnit.Framework;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.Student;
using Workspace.Backend.Models;
using Workspace.Backend.Services.StudentService;
using Workspace.Backend.Test.Infrastructure;

namespace Workspace.Backend.Test.Services;

[TestFixture]
public class StudentServiceTests : TestBase<StudentService>
{
    private DataContext _context = null!;
    private StudentService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
            
        _context = new DataContext(options);
        // Ensure database is clean
        _context.Database.EnsureDeleted();
        _context.Database.EnsureCreated();

        _service = new StudentService(_context, Mapper, LoggerMock.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    [Test]
    public async Task SearchStudentsAsync_WhenRequestIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _service.SearchStudentsAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task SearchStudentsAsync_WhenSearchingByName_ReturnsMatchingStudents()
    {
        // Arrange
        _context.Students.AddRange(
            new Student { Id = 1, FirstName = "John", LastName = "Doe" },
            new Student { Id = 2, FirstName = "Jane", LastName = "Smith" },
            new Student { Id = 3, FirstName = "Bob", LastName = "Brown" }
        );
        await _context.SaveChangesAsync();

        var request = new StudentSearchRequestDto { Query = "John" };

        // Act
        var result = await _service.SearchStudentsAsync(request);

        // Assert
        result.Results.Should().HaveCount(1);
        result.Results.First().FirstName.Should().Be("John");
        result.TotalCount.Should().Be(1);
    }

    [Test]
    public async Task SearchStudentsAsync_WhenFilteringByMultipleCriteria_ReturnsMatchingStudents()
    {
        // Arrange
        var student1 = new Student { Id = 1, FirstName = "John", LastName = "Doe" }; // Term matches, ClassYear matches, Letter matches
        var student2 = new Student { Id = 2, FirstName = "Jane", LastName = "Doe" }; // Term matches, ClassYear matches, Letter MISMATCH
        var student3 = new Student { Id = 3, FirstName = "Bob", LastName = "Brown" }; // Term MISMATCH
        
        _context.Students.AddRange(student1, student2, student3);
        
        _context.CompetitionParticipants.AddRange(
            new CompetitionParticipant(1, 1, 2024, "A", 2023),
            new CompetitionParticipant(1, 2, 2024, "B", 2023)
        );
        
        await _context.SaveChangesAsync();

        var request = new StudentSearchRequestDto 
        { 
            Query = "Doe", 
            ClassYear = 2024,
            ClassLetter = "A"
        };

        // Act
        var result = await _service.SearchStudentsAsync(request);

        // Assert
        result.Results.Should().HaveCount(1);
        result.Results.First().FirstName.Should().Be("John");
    }

    [Test]
    public async Task SearchStudentsAsync_WhenSearchingMultipleTerms_ReturnsStudentsMatchingAllTerms()
    {
        // Arrange
        _context.Students.AddRange(
            new Student { Id = 1, FirstName = "John", LastName = "Doe" },   // Matches "John" AND "Doe"
            new Student { Id = 2, FirstName = "John", LastName = "Smith" }, // Matches "John" ONLY
            new Student { Id = 3, FirstName = "Jane", LastName = "Doe" }    // Matches "Doe" ONLY
        );
        await _context.SaveChangesAsync();

        var request = new StudentSearchRequestDto { Query = "John Doe" };

        // Act
        var result = await _service.SearchStudentsAsync(request);

        // Assert
        result.Results.Should().HaveCount(1);
        result.Results.First().FirstName.Should().Be("John");
        result.Results.First().LastName.Should().Be("Doe");
    }

    [Test]
    public async Task SearchStudentsAsync_WithLimit_RespectsPagination()
    {
        // Arrange
        for (int i = 1; i <= 10; i++)
        {
            _context.Students.Add(new Student { Id = i, FirstName = $"Student{i}", LastName = "Test" });
        }
        await _context.SaveChangesAsync();

        var request = new StudentSearchRequestDto { Query = "", Limit = 5 };

        // Act
        var result = await _service.SearchStudentsAsync(request);

        // Assert
        result.Results.Should().HaveCount(5);
        result.TotalCount.Should().Be(10);
    }

    // --- Class history from language exams (#156) ---

    private static Competition CompetitionOn(int id, DateOnly date) => new() { Id = id, Name = $"Verseny {id}", Date = date };

    [Test]
    public async Task SearchStudentsAsync_StudentWithOnlyLanguageExam_GetsClassFromExam()
    {
        _context.Students.Add(new Student { Id = 1, FirstName = "László", LastName = "Bodri" });
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, Language = "Francia", Level = "B2", Date = new DateOnly(2025, 10, 15), ClassYear = 9, ClassLetter = "c" });
        await _context.SaveChangesAsync();

        var result = await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Bodri" });

        var student = result.Results.Single();
        student.CurrentClassYear.Should().Be(9);
        student.CurrentClassLetter.Should().Be("c");
        student.CurrentSchoolYear.Should().Be(2025);
        student.Participations.Should().BeEmpty();
        student.LanguageExams.Should().ContainSingle(e => e.Language == "Francia" && e.SchoolYear == 2025);
    }

    [Test]
    public async Task SearchStudentsAsync_CurrentClassIsTheMostRecentAcrossCompetitionsAndExams()
    {
        _context.Students.Add(new Student { Id = 1, FirstName = "Anna", LastName = "Kiss" });
        _context.Competitions.AddRange(CompetitionOn(1, new DateOnly(2024, 11, 10)), CompetitionOn(2, new DateOnly(2026, 10, 5)));
        _context.CompetitionParticipants.AddRange(
            new CompetitionParticipant(1, 1, 9, "a", 2024),
            new CompetitionParticipant(2, 1, 11, "a", 2026));
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, Date = new DateOnly(2025, 12, 1), ClassYear = 10, ClassLetter = "a" });
        await _context.SaveChangesAsync();

        var newest = (await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Kiss" })).Results.Single();
        newest.CurrentClassYear.Should().Be(11);
        newest.CurrentSchoolYear.Should().Be(2026);

        _context.LanguageExams.Add(new LanguageExam { Id = 2, StudentId = 1, Date = new DateOnly(2026, 12, 1), ClassYear = 11, ClassLetter = "b" });
        await _context.SaveChangesAsync();

        var afterLaterExam = (await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Kiss" })).Results.Single();
        afterLaterExam.CurrentClassLetter.Should().Be("b");
    }

    [Test]
    public async Task SearchStudentsAsync_ExamWithoutRecordedClass_IsIgnoredForCurrentClass()
    {
        _context.Students.Add(new Student { Id = 1, FirstName = "Régi", LastName = "Vizsgázó" });
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, Date = new DateOnly(2024, 5, 1) });
        await _context.SaveChangesAsync();

        var student = (await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Vizsgázó" })).Results.Single();

        student.CurrentClassYear.Should().BeNull();
        student.LanguageExams.Should().ContainSingle();
    }

    [Test]
    public async Task SearchStudentsAsync_ClassAndSchoolYearFilters_MatchLanguageExams()
    {
        _context.Students.AddRange(
            new Student { Id = 1, FirstName = "Anna", LastName = "Nagy" },
            new Student { Id = 2, FirstName = "Béla", LastName = "Nagy" });
        _context.LanguageExams.AddRange(
            new LanguageExam { Id = 1, StudentId = 1, Date = new DateOnly(2026, 3, 1), ClassYear = 10, ClassLetter = "b" },
            new LanguageExam { Id = 2, StudentId = 2, Date = new DateOnly(2026, 10, 1), ClassYear = 10, ClassLetter = "b" });
        await _context.SaveChangesAsync();

        var byClass = await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Nagy", ClassYear = 10, ClassLetter = "B" });
        byClass.Results.Should().HaveCount(2);

        var bySchoolYear = await _service.SearchStudentsAsync(new StudentSearchRequestDto { Query = "Nagy", SchoolYear = 2025 });
        bySchoolYear.Results.Should().ContainSingle(s => s.FirstName == "Anna");
    }
}
