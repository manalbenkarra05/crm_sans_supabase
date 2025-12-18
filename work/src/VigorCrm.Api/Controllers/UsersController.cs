using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Users;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("users")]
[Authorize] // nécessite un JWT
public class UsersController : ControllerBase
{
    private readonly IUsersService _users;
    private readonly CreateUserValidator _createValidator = new();
    private readonly UpdateUserValidator _updateValidator = new();

    public UsersController(IUsersService users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? active,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _users.GetAllAsync(
            search,
            active,
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 200));

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var u = await _users.GetByIdAsync(id);
        return u is null ? NotFound() : Ok(u);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        var vr = await _createValidator.ValidateAsync(req);
        if (!vr.IsValid)
            return BadRequest(vr.ToDictionary()); // <- correction

        var created = await _users.CreateAsync(req);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest req)
    {
        var vr = await _updateValidator.ValidateAsync(req);
        if (!vr.IsValid)
            return BadRequest(vr.ToDictionary()); // <- correction

        var updated = await _users.UpdateAsync(id, req);
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> PatchStatus(Guid id, [FromBody] PatchUserStatusRequest req)
    {
        var updated = await _users.SetStatusAsync(id, req.IsActive);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _users.DeleteAsync(id);
        return NoContent();
    }
}
