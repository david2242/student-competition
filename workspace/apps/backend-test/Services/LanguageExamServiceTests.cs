using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.LanguageExam;
using Workspace.Backend.Models;
using Workspace.Backend.Services.LanguageExamService;
using Workspace.Backend.Test.Infrastructure;

namespace Workspace.Backend.Test.Services;

[TestFixture]
public class LanguageExamServiceTests : TestBase<LanguageExamService>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly LastSchoolYear = Today.AddYears(-1);

    private DataContext _context = null!;
    private Mock<UserManager<IdentityUser>> _userManagerMock = null!;
    private LanguageExamService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new DataContext(options);
        _context.Database.EnsureCreated();

        var userStoreMock = new Mock<IUserStore<IdentityUser>>();
        _userManagerMock = new Mock<UserManager<IdentityUser>>(userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _service = new LanguageExamService(Mapper, _context, _userManagerMock.Object);

        _context.Students.Add(new Student { Id = 1, FirstName = "Anna", LastName = "Kiss" });
        _context.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    private void SetupUser(string userId, bool isAdmin)
    {
        var user = new IdentityUser { Id = userId };
        _context.Users.Add(user);
        _context.SaveChanges();
        _userManagerMock.Setup(x => x.FindByIdAsync(userId)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.IsInRoleAsync(user, "admin")).ReturnsAsync(isAdmin);
    }

    private static AddLanguageExamRequestDto NewExam(DateOnly date) => new()
    {
        StudentId = 1, Language = "Angol", Level = "B2", Type = "Komplex", Teacher = "Tanár", ExamBody = "ECL", Date = date
    };

    private static UpdateLanguageExamRequestDto ExamUpdate(DateOnly date) => new()
    {
        StudentId = 1, Language = "Angol", Level = "B2", Type = "Komplex", Teacher = "Tanár", ExamBody = "ECL", Date = date
    };

    [Test]
    public async Task AddAsync_ContributorWithDateInCurrentSchoolYear_Succeeds()
    {
        SetupUser("contributor-1", isAdmin: false);

        var result = await _service.AddAsync(NewExam(Today), "contributor-1");

        result.Date.Should().Be(Today);
    }

    [Test]
    public async Task AddAsync_ContributorWithDateOutsideCurrentSchoolYear_ThrowsUnauthorized()
    {
        SetupUser("contributor-1", isAdmin: false);

        Func<Task> act = () => _service.AddAsync(NewExam(LastSchoolYear), "contributor-1");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _context.LanguageExams.Should().BeEmpty();
    }

    [Test]
    public async Task AddAsync_AdminWithDateOutsideCurrentSchoolYear_Succeeds()
    {
        SetupUser("admin-1", isAdmin: true);

        var result = await _service.AddAsync(NewExam(LastSchoolYear), "admin-1");

        result.Date.Should().Be(LastSchoolYear);
    }

    [Test]
    public async Task UpdateAsync_ContributorMovesDateToPreviousSchoolYear_ThrowsUnauthorized()
    {
        SetupUser("contributor-1", isAdmin: false);
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, CreatorId = "contributor-1", Date = Today });
        await _context.SaveChangesAsync();

        Func<Task> act = () => _service.UpdateAsync(1, ExamUpdate(LastSchoolYear), "contributor-1");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        (await _context.LanguageExams.FindAsync(1))!.Date.Should().Be(Today);
    }

    [Test]
    public async Task UpdateAsync_AdminMovesDateToPreviousSchoolYear_Succeeds()
    {
        SetupUser("admin-1", isAdmin: true);
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, CreatorId = "someone", Date = Today });
        await _context.SaveChangesAsync();

        var result = await _service.UpdateAsync(1, ExamUpdate(LastSchoolYear), "admin-1");

        result.Date.Should().Be(LastSchoolYear);
    }
}
