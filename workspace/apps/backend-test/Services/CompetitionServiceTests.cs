using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Workspace.Backend.Data;
using Workspace.Backend.Models;
using Workspace.Backend.Dtos.Competition;
using Workspace.Backend.Dtos.Student;
using Workspace.Backend.Services.CompetitionService;
using Workspace.Backend.Services.ReferenceListService;
using Workspace.Backend.Test.Infrastructure;

namespace Workspace.Backend.Test.Services;

[TestFixture]
public class CompetitionServiceTests : TestBase<CompetitionService>
{
    private DataContext _context = null!;
    private Mock<UserManager<IdentityUser>> _userManagerMock = null!;
    private Mock<IHttpContextAccessor> _httpContextAccessorMock = null!;
    private CompetitionService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _context = new DataContext(options);
        _context.Database.EnsureCreated();

        // Helper to mock UserManager
        var userStoreMock = new Mock<IUserStore<IdentityUser>>();
        _userManagerMock = new Mock<UserManager<IdentityUser>>(userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        
        _httpContextAccessorMock = new Mock<IHttpContextAccessor>();

        _service = new CompetitionService(
            Mapper, _context, _userManagerMock.Object, _httpContextAccessorMock.Object,
            new SubjectListService(_context, Mapper), new TeacherListService(_context, Mapper));
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    [Test]
    public async Task GetAll_WhenCompetitionsExist_ReturnsMappedDtos()
    {
        // Arrange
        var creator = new IdentityUser { Id = "user1", UserName = "creator" };
        _context.Users.Add(creator);
        
        var competition = new Competition 
        { 
            Id = 1, 
            Name = "Math Competition", 
            Date = DateOnly.FromDateTime(DateTime.Today),
            CreatorId = "user1"
        };
        _context.Competitions.Add(competition);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAll();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Math Competition");
    }

    [Test]
    public async Task GetSingle_WhenCompetitionExists_ReturnsMappedDto()
    {
        // Arrange
        var competition = new Competition 
        { 
            Id = 1, 
            Name = "Physics Competition", 
            Date = DateOnly.FromDateTime(DateTime.Today) 
        };
        _context.Competitions.Add(competition);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetSingle(1);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Physics Competition");
    }

    [Test]
    public void GetSingle_WhenCompetitionDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Act
        Func<Task> act = async () => await _service.GetSingle(999);

        // Assert
        act.Should().ThrowAsync<KeyNotFoundException>();
    }
    [Test]
    public async Task AddCompetition_WhenSuccessful_CreatesCompetitionAndParticipants()
    {
        // Arrange
        var userId = "user-123";
        var user = new IdentityUser { Id = userId, UserName = "test@example.com" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        _userManagerMock.Setup(x => x.FindByIdAsync(userId)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.IsInRoleAsync(user, "admin")).ReturnsAsync(true);

        var request = new AddCompetitionRequestDto
        {
            Name = "New Competition",
            Location = "Test Loc",
            Date = DateOnly.FromDateTime(DateTime.Today),
            Participants = new List<ParticipantDto>
            {
                new() { FirstName = "New", LastName = "Student", ClassYear = 10, ClassLetter = "A" }
            }
        };

        // Act
        var result = await _service.AddCompetition(request, userId);

        // Assert
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("New Competition");
        
        var competitions = await _context.Competitions.Include(c => c.CompetitionParticipants).ToListAsync();
        competitions.Should().HaveCount(1);
        competitions[0].CompetitionParticipants.Should().HaveCount(1);
        
        var students = await _context.Students.ToListAsync();
        students.Should().HaveCount(1);
        students[0].FirstName.Should().Be("New");
    }

    [Test]
    public async Task UpdateCompetition_WhenUserIsCreator_UpdatesSuccessfully()
    {
        // Arrange
        var userId = "creator-123";
        var user = new IdentityUser { Id = userId };
        _context.Users.Add(user);

        var competition = new Competition 
        { 
            Id = 1, 
            Name = "Old Name", 
            CreatorId = userId,
            Date = DateOnly.FromDateTime(DateTime.Today)
        };
        _context.Competitions.Add(competition);
        await _context.SaveChangesAsync();

        _userManagerMock.Setup(x => x.FindByIdAsync(userId)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.IsInRoleAsync(user, "admin")).ReturnsAsync(false);

        var updateRequest = new UpdateCompetitionRequestDto
        {
            Name = "New Name",
            Date = DateOnly.FromDateTime(DateTime.Today)
        };

        // Act
        var result = await _service.UpdateCompetition(1, updateRequest, userId);

        // Assert
        result.Name.Should().Be("New Name");
        var dbComp = await _context.Competitions.FindAsync(1);
        dbComp!.Name.Should().Be("New Name");
    }

    [Test]
    public async Task UpdateCompetition_WhenUserNotCreatorAndNotAdmin_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var creatorId = "creator-123";
        var otherUserId = "other-123";
        var otherUser = new IdentityUser { Id = otherUserId };

        var competition = new Competition { Id = 1, CreatorId = creatorId };
        _context.Competitions.Add(competition);
        await _context.SaveChangesAsync();

        _userManagerMock.Setup(x => x.FindByIdAsync(otherUserId)).ReturnsAsync(otherUser);
        _userManagerMock.Setup(x => x.IsInRoleAsync(otherUser, "admin")).ReturnsAsync(false);

        // Act
        Func<Task> act = async () => await _service.UpdateCompetition(1, new UpdateCompetitionRequestDto(), otherUserId);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    // ---- SearchCompetitionsAsync tests ----

    private async Task SeedSearchData()
    {
        var student1 = new Student { Id = 1, FirstName = "Kovács", LastName = "Anna" };
        var student2 = new Student { Id = 2, FirstName = "Kiss", LastName = "Béla" };
        _context.Students.AddRange(student1, student2);

        var matematika = new Subject { Id = 1, Name = "Matematika" };
        var fizika = new Subject { Id = 2, Name = "Fizika" };
        var kemia = new Subject { Id = 3, Name = "Kémia" };
        var kovacs = new Teacher { Id = 1, Name = "Kovács Tanár" };
        var nagy = new Teacher { Id = 2, Name = "Nagy Tanár" };
        _context.Subjects.AddRange(matematika, fizika, kemia);
        _context.Teachers.AddRange(kovacs, nagy);

        var c1 = new Competition
        {
            Id = 10,
            Name = "OKTV Matematika",
            Subjects = { matematika },
            Teachers = { kovacs },
            Level = Models.Level.National,
            Round = Models.Round.National,
            Date = new DateOnly(2025, 3, 1),
            Result = new Result { Position = 1, NextRound = false }
        };
        var c2 = new Competition
        {
            Id = 11,
            Name = "Fizika verseny",
            Subjects = { fizika },
            Teachers = { nagy },
            Level = Models.Level.Local,
            Round = Models.Round.School,
            Date = new DateOnly(2024, 11, 15),
            Result = new Result { NextRound = true }
        };
        var c3 = new Competition
        {
            Id = 12,
            Name = "Kémia olimpia",
            Subjects = { kemia },
            Teachers = { kovacs },
            Level = Models.Level.Regional,
            Round = Models.Round.Regional,
            Date = new DateOnly(2025, 1, 20),
            Result = new Result { SpecialPrize = true }
        };
        _context.Competitions.AddRange(c1, c2, c3);
        await _context.SaveChangesAsync();

        _context.CompetitionParticipants.AddRange(
            new CompetitionParticipant(10, 1, 11, "A", 2024),
            new CompetitionParticipant(11, 2, 9, "B", 2024),
            new CompetitionParticipant(12, 1, 11, "A", 2024)
        );
        await _context.SaveChangesAsync();
    }

    [Test]
    public async Task SearchCompetitions_NoFilters_ReturnsAll()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto());
        result.Should().HaveCount(3);
    }

    [Test]
    public async Task SearchCompetitions_ByName_ReturnsPartialMatch()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { Name = "mat" });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("OKTV Matematika");
    }

    [Test]
    public async Task SearchCompetitions_BySubjectId_ReturnsOnlyThatSubject()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { SubjectId = 2 });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByTeacherId_ReturnsOnlyThatTeacher()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { TeacherId = 1 });
        result.Should().HaveCount(2);
    }

    [Test]
    public async Task SearchCompetitions_ByLevel_ReturnsExactMatch()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { Level = Models.Level.Local });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByRound_ReturnsExactMatch()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { Round = Models.Round.National });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("OKTV Matematika");
    }

    [Test]
    public async Task SearchCompetitions_ByDateFrom_ReturnsResultsOnOrAfter()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { DateFrom = new DateOnly(2025, 1, 1) });
        result.Should().HaveCount(2);
        result.Should().NotContain(r => r.Name == "Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByDateTo_ReturnsResultsOnOrBefore()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { DateTo = new DateOnly(2024, 12, 31) });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByStudentName_ReturnsCompetitionsWithParticipant()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { StudentName = "Kovács" });
        result.Should().HaveCount(2);
    }

    [Test]
    public async Task SearchCompetitions_ByStudentId_ReturnsCompetitionsWithParticipant()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { StudentId = 2 });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByNextRound_ReturnsMatchingCompetitions()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { NextRound = true });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Fizika verseny");
    }

    [Test]
    public async Task SearchCompetitions_ByHasResult_ReturnsCompetitionsWithAnyResult()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { HasResult = true });
        result.Should().HaveCount(3);
    }

    [Test]
    public async Task SearchCompetitions_CombinedFilters_AppliesAndLogic()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto
        {
            TeacherId = 1,
            Level = Models.Level.National
        });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("OKTV Matematika");
    }

    [Test]
    public async Task SearchCompetitions_IsOktv_ReturnsOnlyOktvLevelCompetitions()
    {
        await SeedSearchData();

        var oktvComp = new Competition
        {
            Id = 20,
            Name = "OKTV Fizika",
            Level = Models.Level.National,
            Round = "OKTV_ROUND_TWO",
            Date = new DateOnly(2025, 2, 10),
            Result = new Result()
        };
        _context.Competitions.Add(oktvComp);
        await _context.SaveChangesAsync();

        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { IsOktv = true });
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("OKTV Fizika");
    }

    [Test]
    public async Task SearchCompetitions_NoMatch_ReturnsEmptyList()
    {
        await SeedSearchData();
        var result = await _service.SearchCompetitionsAsync(new CompetitionSearchRequestDto { Name = "nonexistent-xyzzy" });
        result.Should().BeEmpty();
    }

    // --- School year rule (#151) ---

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly LastSchoolYear = Today.AddYears(-1);

    private IdentityUser SetupUser(string userId, bool isAdmin)
    {
        var user = new IdentityUser { Id = userId };
        _userManagerMock.Setup(x => x.FindByIdAsync(userId)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.IsInRoleAsync(user, "admin")).ReturnsAsync(isAdmin);
        _userManagerMock.Setup(x => x.IsInRoleAsync(user, "contributor")).ReturnsAsync(!isAdmin);
        return user;
    }

    private static AddCompetitionRequestDto NewCompetition(DateOnly date) => new()
    {
        Name = "Competition",
        Location = "Loc",
        Date = date,
        Participants = new List<ParticipantDto>
        {
            new() { FirstName = "New", LastName = "Student", ClassYear = 9, ClassLetter = "A" }
        }
    };

    [Test]
    public async Task AddCompetition_ContributorWithDateOutsideCurrentSchoolYear_ThrowsUnauthorized()
    {
        SetupUser("contributor-1", isAdmin: false);

        Func<Task> act = () => _service.AddCompetition(NewCompetition(LastSchoolYear), "contributor-1");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _context.Competitions.Should().BeEmpty();
    }

    [Test]
    public async Task AddCompetition_AdminWithDateOutsideCurrentSchoolYear_Succeeds()
    {
        var admin = SetupUser("admin-1", isAdmin: true);
        _context.Users.Add(admin);
        await _context.SaveChangesAsync();

        await _service.AddCompetition(NewCompetition(LastSchoolYear), "admin-1");

        _context.Competitions.Should().ContainSingle(c => c.Date == LastSchoolYear);
    }

    [Test]
    public async Task UpdateCompetition_ContributorMovesDateToPreviousSchoolYear_ThrowsUnauthorized()
    {
        SetupUser("contributor-1", isAdmin: false);
        _context.Competitions.Add(new Competition { Id = 1, Name = "Current", CreatorId = "contributor-1", Date = Today });
        await _context.SaveChangesAsync();

        Func<Task> act = () => _service.UpdateCompetition(1, new UpdateCompetitionRequestDto { Name = "Current", Date = LastSchoolYear }, "contributor-1");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        (await _context.Competitions.FindAsync(1))!.Date.Should().Be(Today);
    }

    // --- Subjects and teachers from the lists (#168) ---

    private void SeedLists()
    {
        _context.Subjects.AddRange(
            new Subject { Id = 1, Name = "Matematika" },
            new Subject { Id = 2, Name = "Ásványtan", IsArchived = true });
        _context.Teachers.AddRange(
            new Teacher { Id = 1, Name = "Tóth Gabriella" },
            new Teacher { Id = 2, Name = "Albert Judit" },
            new Teacher { Id = 3, Name = "Régi Tanár", IsArchived = true });
        _context.SaveChanges();
    }

    [Test]
    public async Task AddCompetition_WithActiveItems_SavesThemSortedInTheResponse()
    {
        SetupUser("contributor-1", isAdmin: false);
        SeedLists();
        var request = NewCompetition(Today);
        request.SubjectIds = new List<int> { 1 };
        request.TeacherIds = new List<int> { 1, 2 };

        var result = await _service.AddCompetition(request, "contributor-1");

        var saved = result.Single();
        saved.Subjects.Select(s => s.Name).Should().Equal("Matematika");
        saved.Teachers.Select(t => t.Name).Should().Equal("Albert Judit", "Tóth Gabriella");
    }

    [Test]
    public async Task AddCompetition_WithArchivedSubject_ThrowsValidationAndSavesNothing()
    {
        SetupUser("contributor-1", isAdmin: false);
        SeedLists();
        var request = NewCompetition(Today);
        request.SubjectIds = new List<int> { 2 };

        Func<Task> act = () => _service.AddCompetition(request, "contributor-1");

        await act.Should().ThrowAsync<Workspace.Backend.Exceptions.ValidationException>().WithMessage("*Ásványtan*");
        _context.Competitions.Should().BeEmpty();
    }

    [Test]
    public async Task AddCompetition_WithUnknownTeacher_ThrowsValidation()
    {
        SetupUser("contributor-1", isAdmin: false);
        SeedLists();
        var request = NewCompetition(Today);
        request.SubjectIds = new List<int> { 1 };
        request.TeacherIds = new List<int> { 99 };

        Func<Task> act = () => _service.AddCompetition(request, "contributor-1");

        await act.Should().ThrowAsync<Workspace.Backend.Exceptions.ValidationException>();
    }

    private async Task SeedCompetitionWithArchivedTeacher()
    {
        SeedLists();
        var competition = new Competition
        {
            Id = 1, Name = "Régi verseny", Date = Today, CreatorId = "contributor-1",
            Subjects = { _context.Subjects.Find(1)! },
            Teachers = { _context.Teachers.Find(3)! }
        };
        _context.Competitions.Add(competition);
        await _context.SaveChangesAsync();
    }

    private static UpdateCompetitionRequestDto UpdateWith(List<int> teacherIds) => new()
    {
        Name = "Régi verseny", Location = "Loc", Date = Today,
        SubjectIds = new List<int> { 1 }, TeacherIds = teacherIds
    };

    [Test]
    public async Task UpdateCompetition_KeepingTheArchivedTeacherAlreadyOnIt_Succeeds()
    {
        SetupUser("contributor-1", isAdmin: false);
        await SeedCompetitionWithArchivedTeacher();

        var result = await _service.UpdateCompetition(1, UpdateWith(new List<int> { 3, 1 }), "contributor-1");

        result.Teachers.Select(t => t.Name).Should().Equal("Régi Tanár", "Tóth Gabriella");
    }

    [Test]
    public async Task UpdateCompetition_ReplacingTheArchivedTeacher_ThenAddingItBack_ThrowsValidation()
    {
        SetupUser("contributor-1", isAdmin: false);
        await SeedCompetitionWithArchivedTeacher();
        await _service.UpdateCompetition(1, UpdateWith(new List<int> { 1 }), "contributor-1");

        Func<Task> act = () => _service.UpdateCompetition(1, UpdateWith(new List<int> { 1, 3 }), "contributor-1");

        await act.Should().ThrowAsync<Workspace.Backend.Exceptions.ValidationException>().WithMessage("*Régi Tanár*");
    }
}
