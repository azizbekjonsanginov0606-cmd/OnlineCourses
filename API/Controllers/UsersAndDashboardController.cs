using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Application.Common;
using Application.DTOs;
using Application.Interfaces.Services;
using Domain.Entities;

namespace WebApi.Controllers;

// ===== USERS CONTROLLER =====
[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserManager<ApplicationUser> userManager, ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    // GET /api/users
    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            pageSize = Math.Clamp(pageSize, 1, 50);
            page = Math.Max(1, page);

            var total = await _userManager.Users.CountAsync();
            var users = await _userManager.Users
                .OrderBy(u => u.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = new List<UserDto>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                dtos.Add(new UserDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email!,
                    Role = roles.FirstOrDefault() ?? "",
                    CreatedAt = user.CreatedAt
                });
            }

            return Ok(PagedResult<UserDto>.Create(dtos, total, page, pageSize));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetUsers");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/users/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
                return NotFound(new { error = "Корбар ёфт нашуд" });

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email!,
                Role = roles.FirstOrDefault() ?? "",
                CreatedAt = user.CreatedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetUser {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // PUT /api/users/{id}/role
    [HttpPut("{id}/role")]
    public async Task<IActionResult> UpdateUserRole(string id, [FromBody] UpdateUserRoleDto dto)
    {
        try
        {
            var validRoles = new[] { UserRoles.Admin, UserRoles.Instructor, UserRoles.Student };
            if (!validRoles.Contains(dto.Role))
                return BadRequest(new { error = "Нақши нодуруст" });

            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
                return NotFound(new { error = "Корбар ёфт нашуд" });

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, dto.Role);

            _logger.LogInformation("User {Id} role changed to {Role}", id, dto.Role);
            return Ok(new { message = $"Нақши корбар ба '{dto.Role}' иваз шуд" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateUserRole {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // DELETE /api/users/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        try
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (id == currentUserId)
                return BadRequest(new { error = "Шумо наметавонед аккаунти худро нест кунед" });

            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
                return NotFound(new { error = "Корбар ёфт нашуд" });

            await _userManager.DeleteAsync(user);
            _logger.LogInformation("User {Id} deleted by admin", id);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteUser {Id}", id);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }
}

