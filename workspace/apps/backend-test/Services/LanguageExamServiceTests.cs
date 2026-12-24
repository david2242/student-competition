using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Moq;
using NUnit.Framework;
using Workspace.Backend.Data;
using Workspace.Backend.Dtos.LanguageExam;
using Workspace.Backend.Models;
using Workspace.Backend.Services.LanguageExamService;
using Workspace.Backend.Services.ReferenceListService;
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

        _service = new LanguageExamService(Mapper, _context, _userManagerMock.Object, new TeacherListService(_context, Mapper));

        _context.Students.Add(new Student { Id = 1, FirstName = "Anna", LastName = "Kiss" });
        _context.Teachers.AddRange(
            new Teacher { Id = 1, Name = "Tóth Gabriella" },
            new Teacher { Id = 2, Name = "Régi Tanár", IsArchived = true });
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
        StudentId = 1, ClassYear = 10, ClassLetter = "B", Language = "Angol", Level = "B2", Type = "Komplex", TeacherId = 1, ExamBody = "ECL", Date = date
    };

    private static UpdateLanguageExamRequestDto ExamUpdate(DateOnly date) => new()
    {
        StudentId = 1, ClassYear = 10, ClassLetter = "B", Language = "Angol", Level = "B2", Type = "Komplex", TeacherId = 1, ExamBody = "ECL", Date = date
    };

    // --- Teacher from the list (#168) ---

    [Test]
    public async Task AddAsync_WithActiveTeacher_ReturnsTheTeacherFromTheList()
    {
        SetupUser("contributor-1", isAdmin: false);

        var result = await _service.AddAsync(NewExam(Today), "contributor-1");

        result.Teacher.Id.Should().Be(1);
        result.Teacher.Name.Should().Be("Tóth Gabriella");
    }

    [Test]
    public async Task AddAsync_WithArchivedTeacher_ThrowsValidation()
    {
        SetupUser("contributor-1", isAdmin: false);
        var dto = NewExam(Today);
        dto.TeacherId = 2;

        Func<Task> act = () => _service.AddAsync(dto, "contributor-1");

        await act.Should().ThrowAsync<Workspace.Backend.Exceptions.ValidationException>().WithMessage("*Régi Tanár*");
        _context.LanguageExams.Should().BeEmpty();
    }

    [Test]
    public async Task AddAsync_WithUnknownTeacher_ThrowsValidation()
    {
        SetupUser("contributor-1", isAdmin: false);
        var dto = NewExam(Today);
        dto.TeacherId = 99;

        Func<Task> act = () => _service.AddAsync(dto, "contributor-1");

        await act.Should().ThrowAsync<Workspace.Backend.Exceptions.ValidationException>();
    }

    [Test]
    public async Task UpdateAsync_KeepingTheArchivedTeacherAlreadyOnTheExam_Succeeds()
    {
        SetupUser("contributor-1", isAdmin: false);
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, TeacherId = 2, CreatorId = "contributor-1", Date = Today });
        await _context.SaveChangesAsync();
        var dto = ExamUpdate(Today);
        dto.TeacherId = 2;

        var result = await _service.UpdateAsync(1, dto, "contributor-1");

        result.Teacher.Name.Should().Be("Régi Tanár");
    }

    [Test]
    public async Task SearchAsync_ByTeacherId_ReturnsOnlyThatTeachersExams()
    {
        _context.LanguageExams.AddRange(
            new LanguageExam { Id = 1, StudentId = 1, TeacherId = 1, Date = Today },
            new LanguageExam { Id = 2, StudentId = 1, TeacherId = 2, Date = Today });
        await _context.SaveChangesAsync();

        var result = await _service.SearchAsync(new LanguageExamSearchRequestDto { TeacherId = 2 });

        result.Should().ContainSingle().Which.Id.Should().Be(2);
    }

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

    // --- Student resolution and class (#156) ---

    [Test]
    public async Task AddAsync_WithNewStudentName_CreatesStudentTogetherWithExam()
    {
        SetupUser("contributor-1", isAdmin: false);
        var dto = NewExam(Today);
        dto.StudentId = null;
        dto.FirstName = " László ";
        dto.LastName = "Bodri";

        var result = await _service.AddAsync(dto, "contributor-1");

        var student = await _context.Students.SingleAsync(s => s.LastName == "Bodri");
        student.FirstName.Should().Be("László");
        result.StudentId.Should().Be(student.Id);
        result.StudentFirstName.Should().Be("László");
        _context.Students.Should().HaveCount(2);
    }

    [Test]
    public async Task AddAsync_WithNewStudentNamedLikeExistingOne_StillCreatesNewStudent()
    {
        SetupUser("contributor-1", isAdmin: false);
        var dto = NewExam(Today);
        dto.StudentId = null;
        dto.FirstName = "Anna";
        dto.LastName = "Kiss";

        var result = await _service.AddAsync(dto, "contributor-1");

        result.StudentId.Should().NotBe(1);
        _context.Students.Count(s => s.FirstName == "Anna" && s.LastName == "Kiss").Should().Be(2);
    }

    [Test]
    public async Task AddAsync_StoresClassAtTimeOfExam()
    {
        SetupUser("contributor-1", isAdmin: false);

        var result = await _service.AddAsync(NewExam(Today), "contributor-1");

        result.ClassYear.Should().Be(10);
        result.ClassLetter.Should().Be("b");
        result.SchoolYear.Should().Be(Today.Month >= 9 ? Today.Year : Today.Year - 1);
    }

    [Test]
    public async Task AddAsync_WithUnknownStudentId_ThrowsKeyNotFound()
    {
        SetupUser("contributor-1", isAdmin: false);
        var dto = NewExam(Today);
        dto.StudentId = 999;

        Func<Task> act = () => _service.AddAsync(dto, "contributor-1");

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _context.LanguageExams.Should().BeEmpty();
    }

    [Test]
    public async Task UpdateAsync_CanSwitchToNewStudentAndChangeClass()
    {
        SetupUser("contributor-1", isAdmin: false);
        _context.LanguageExams.Add(new LanguageExam { Id = 1, StudentId = 1, CreatorId = "contributor-1", Date = Today, ClassYear = 9, ClassLetter = "a" });
        await _context.SaveChangesAsync();
        var dto = ExamUpdate(Today);
        dto.StudentId = null;
        dto.FirstName = "Jakab";
        dto.LastName = "Gipsz";
        dto.ClassYear = 11;
        dto.ClassLetter = "C";

        var result = await _service.UpdateAsync(1, dto, "contributor-1");

        result.StudentLastName.Should().Be("Gipsz");
        result.ClassYear.Should().Be(11);
        result.ClassLetter.Should().Be("c");
    }

    private static IList<ValidationResult> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Test]
    public void Validation_RequiresEitherStudentIdOrName()
    {
        var neither = NewExam(Today);
        neither.StudentId = null;

        var both = NewExam(Today);
        both.FirstName = "Anna";
        both.LastName = "Kiss";

        var onlyFirstName = NewExam(Today);
        onlyFirstName.StudentId = null;
        onlyFirstName.FirstName = "Anna";

        Validate(neither).Should().ContainSingle(r => r.MemberNames.Contains("StudentId"));
        Validate(both).Should().ContainSingle(r => r.MemberNames.Contains("StudentId"));
        Validate(onlyFirstName).Should().ContainSingle(r => r.MemberNames.Contains("StudentId"));
    }

    [Test]
    public void Validation_AcceptsExistingOrNewStudent_AndRequiresClass()
    {
        var existing = NewExam(Today);
        var newStudent = NewExam(Today);
        newStudent.StudentId = null;
        newStudent.FirstName = "Anna";
        newStudent.LastName = "Kiss";
        var noClass = NewExam(Today);
        noClass.ClassYear = 0;
        noClass.ClassLetter = "";

        Validate(existing).Should().BeEmpty();
        Validate(newStudent).Should().BeEmpty();
        Validate(noClass).Select(r => r.MemberNames.Single()).Should().BeEquivalentTo(new[] { "ClassYear", "ClassLetter" });
    }
}
