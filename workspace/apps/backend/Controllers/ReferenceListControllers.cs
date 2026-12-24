using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workspace.Backend.Dtos.Reference;
using Workspace.Backend.Models;
using Workspace.Backend.Services.ReferenceListService;

namespace Workspace.Backend.Controllers;

/// <summary>Reading is open to every signed-in role (pickers need it); changing the list is for admins.</summary>
[ApiController]
public abstract class ReferenceListController<T> : ControllerBase where T : ReferenceItem
{
  private readonly IReferenceListService<T> _service;

  protected ReferenceListController(IReferenceListService<T> service)
  {
    _service = service;
  }

  [HttpGet(""), Authorize(Roles = "admin,contributor,viewer")]
  public async Task<IActionResult> GetAll([FromQuery] bool includeArchived = false)
  {
    var result = await _service.GetAllAsync(includeArchived);
    return Ok(new ServiceResponse<List<ReferenceItemDto>> { Data = result });
  }

  [HttpPost(""), Authorize(Roles = "admin")]
  public async Task<IActionResult> Add([FromBody] ReferenceItemWriteDto dto)
  {
    var result = await _service.AddAsync(dto.Name);
    return Ok(new ServiceResponse<ReferenceItemDto> { Data = result });
  }

  [HttpPut("{id}"), Authorize(Roles = "admin")]
  public async Task<IActionResult> Rename(int id, [FromBody] ReferenceItemWriteDto dto)
  {
    var result = await _service.RenameAsync(id, dto.Name);
    return Ok(new ServiceResponse<ReferenceItemDto> { Data = result });
  }

  [HttpPost("{id}/archive"), Authorize(Roles = "admin")]
  public async Task<IActionResult> Archive(int id)
  {
    var result = await _service.SetArchivedAsync(id, archived: true);
    return Ok(new ServiceResponse<ReferenceItemDto> { Data = result });
  }

  [HttpPost("{id}/restore"), Authorize(Roles = "admin")]
  public async Task<IActionResult> Restore(int id)
  {
    var result = await _service.SetArchivedAsync(id, archived: false);
    return Ok(new ServiceResponse<ReferenceItemDto> { Data = result });
  }
}

[Route("api/subjects")]
public class SubjectsController : ReferenceListController<Subject>
{
  public SubjectsController(IReferenceListService<Subject> service) : base(service) { }
}

[Route("api/teachers")]
public class TeachersController : ReferenceListController<Teacher>
{
  public TeachersController(IReferenceListService<Teacher> service) : base(service) { }
}
