using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Workspace.Backend.Data;
using Workspace.Backend.Exceptions;
using Workspace.Backend.Models;
using Workspace.Backend.Services.ReferenceListService;
using Workspace.Backend.Test.Infrastructure;

namespace Workspace.Backend.Test.Services;

[TestFixture]
public class ReferenceListServiceTests : TestBase<TeacherListService>
{
    private DataContext _context = null!;
    private TeacherListService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new DataContext(options);
        _service = new TeacherListService(_context, Mapper);

        _context.Teachers.AddRange(
            new Teacher { Id = 1, Name = "Zsoldos Péter" },
            new Teacher { Id = 2, Name = "Ábel Anna" },
            new Teacher { Id = 3, Name = "Bodó Béla" },
            new Teacher { Id = 4, Name = "Régi Tanár", IsArchived = true });
        _context.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    [Test]
    public async Task GetAll_ByDefault_ReturnsActiveOnlyInHungarianOrder()
    {
        var result = await _service.GetAllAsync(includeArchived: false);

        // Hungarian order: Á sorts with A, before B (an ordinal sort would put it last).
        result.Select(t => t.Name).Should().Equal("Ábel Anna", "Bodó Béla", "Zsoldos Péter");
    }

    [Test]
    public async Task GetAll_IncludeArchived_ReturnsArchivedToo()
    {
        var result = await _service.GetAllAsync(includeArchived: true);

        result.Should().HaveCount(4);
        result.Single(t => t.Name == "Régi Tanár").IsArchived.Should().BeTrue();
    }

    [Test]
    public async Task Add_NormalizesWhitespace()
    {
        var result = await _service.AddAsync("  Kiss   Anna ");

        result.Name.Should().Be("Kiss Anna");
        result.IsArchived.Should().BeFalse();
    }

    [TestCase("ábel anna")]
    [TestCase(" Ábel  Anna ")]
    public async Task Add_DuplicateIgnoringCaseAndSpaces_ThrowsValidation(string name)
    {
        Func<Task> act = () => _service.AddAsync(name);

        await act.Should().ThrowAsync<ValidationException>().WithMessage("Már van ilyen nevű tanár*");
    }

    [Test]
    public async Task Add_DuplicateOfArchived_ThrowsValidation()
    {
        Func<Task> act = () => _service.AddAsync("Régi Tanár");

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Add_BlankName_ThrowsValidation()
    {
        Func<Task> act = () => _service.AddAsync("   ");

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Rename_ToNewName_Succeeds()
    {
        var result = await _service.RenameAsync(2, "Ábel-Kovács Anna");

        result.Name.Should().Be("Ábel-Kovács Anna");
        (await _context.Teachers.FindAsync(2))!.Name.Should().Be("Ábel-Kovács Anna");
    }

    [Test]
    public async Task Rename_ToOwnNameInOtherCase_Succeeds()
    {
        var result = await _service.RenameAsync(2, "ÁBEL ANNA");

        result.Name.Should().Be("ÁBEL ANNA");
    }

    [Test]
    public async Task Rename_ToAnotherItemsName_ThrowsValidation()
    {
        Func<Task> act = () => _service.RenameAsync(2, "bodó béla");

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Rename_Unknown_ThrowsNotFound()
    {
        Func<Task> act = () => _service.RenameAsync(99, "Valaki");

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Test]
    public async Task ArchiveThenRestore_TogglesTheFlag()
    {
        (await _service.SetArchivedAsync(1, archived: true)).IsArchived.Should().BeTrue();
        (await _service.GetAllAsync(includeArchived: false)).Should().NotContain(t => t.Id == 1);

        (await _service.SetArchivedAsync(1, archived: false)).IsArchived.Should().BeFalse();
        (await _service.GetAllAsync(includeArchived: false)).Should().Contain(t => t.Id == 1);
    }

    [Test]
    public async Task ResolveForSave_KeepsRequestOrderAndIgnoresDuplicates()
    {
        var result = await _service.ResolveForSaveAsync(new[] { 3, 1, 3 }, alreadyOnRecord: []);

        result.Select(t => t.Id).Should().Equal(3, 1);
    }

    [Test]
    public async Task ResolveForSave_ArchivedAlreadyOnRecord_IsAllowed()
    {
        var result = await _service.ResolveForSaveAsync(new[] { 4 }, alreadyOnRecord: new[] { 4 });

        result.Should().ContainSingle(t => t.Id == 4);
    }

    [Test]
    public async Task ResolveForSave_ArchivedNotOnRecord_ThrowsValidation()
    {
        Func<Task> act = () => _service.ResolveForSaveAsync(new[] { 1, 4 }, alreadyOnRecord: new[] { 1 });

        await act.Should().ThrowAsync<ValidationException>().WithMessage("Archivált tanár nem választható: Régi Tanár");
    }

    [Test]
    public async Task ResolveForSave_UnknownId_ThrowsValidation()
    {
        Func<Task> act = () => _service.ResolveForSaveAsync(new[] { 1, 42 }, alreadyOnRecord: []);

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*42*");
    }
}
