using BackEnd.Modules.Departments.Dtos;
using BackEnd.Modules.Departments.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Modules.Departments.Controllers;

[ApiController]
[Route("/api/v1/departments")]
[Authorize]
public class DepartmentsController(DepartmentService departmentService) : ControllerBase {
  private readonly DepartmentService _departmentService = departmentService;

  // Cualquier usuario autenticado puede consultar
  [HttpGet]
  public async Task<IActionResult> GetAll() =>
    Ok(await _departmentService.GetAllAsync());

  [HttpGet("{id:int}")]
  public async Task<IActionResult> GetById(int id) {
    var department = await _departmentService.GetByIdAsync(id);
    if (department is null)
      return NotFound(new { message = "Departamento no encontrado" });

    return Ok(department);
  }

  // Solo Admin
  [Authorize(Roles = "Admin")]
  [HttpPost]
  public async Task<IActionResult> Create(CreateDepartmentRequestDto dto) {
    var result = await _departmentService.CreateAsync(dto);

    return result.Status switch {
      DepartmentWriteStatus.NameTaken => Conflict(new { message = "Ya existe un departamento con ese nombre" }),
      _ => CreatedAtAction(nameof(GetById), new { id = result.Department!.Id }, result.Department)
    };
  }

  [Authorize(Roles = "Admin")]
  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, UpdateDepartmentRequestDto dto) {
    var result = await _departmentService.UpdateAsync(id, dto);

    return result.Status switch {
      DepartmentWriteStatus.NotFound => NotFound(new { message = "Departamento no encontrado" }),
      DepartmentWriteStatus.NameTaken => Conflict(new { message = "Ya existe un departamento con ese nombre" }),
      _ => Ok(result.Department)
    };
  }

  [Authorize(Roles = "Admin")]
  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id) {
    var deleted = await _departmentService.DeleteAsync(id);
    if (!deleted)
      return NotFound(new { message = "Departamento no encontrado" });

    return NoContent();
  }
}
