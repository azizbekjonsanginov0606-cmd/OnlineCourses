using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Application.Common;
using Application.DTOs;
using Application.DTOs.AuthDTOs;
using Application.Interfaces.Services;
using Domain.Entities;

namespace WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration config,
        IEmailService emailService,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _config = config;
        _emailService = emailService;
        _logger = logger;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto model)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var allowedRoles = new[] { UserRoles.Student, UserRoles.Instructor };
            if (!allowedRoles.Contains(model.Role))
                return BadRequest(new { error = "Нақш нодуруст аст. Танҳо 'Student' ё 'Instructor' иҷозат дорад" });

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser is not null)
                return BadRequest(new { error = "Ин email аллакай сабт шудааст" });

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Registration failed for {Email}: {Errors}", model.Email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            await _userManager.AddToRoleAsync(user, model.Role);
            _logger.LogInformation("User registered: {Email} as {Role}", model.Email, model.Role);

            return Ok(new { message = "Сабт бомуваффақият анҷом ёфт" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration for {Email}", model.Email);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto model)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user is null)
                return Unauthorized(new { error = "Email ё парол нодуруст аст" });

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: false);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Failed login attempt for {Email}", model.Email);
                return Unauthorized(new { error = "Email ё парол нодуруст аст" });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var token = GenerateJwtToken(user, roles);
            var expiresAt = DateTime.UtcNow.AddMinutes(_config.GetValue<int>("Jwt:ExpiresInMinutes", 60));

            _logger.LogInformation("User logged in: {Email}", model.Email);

            return Ok(new AuthResponseDto
            {
                Token = token,
                Email = user.Email!,
                FullName = user.FullName,
                Role = roles.FirstOrDefault() ?? "",
                ExpiresAt = expiresAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for {Email}", model.Email);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // GET /api/auth/me
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId!);
            if (user is null)
                return NotFound(new { error = "Корбар ёфт нашуд" });

            var roles = await _userManager.GetRolesAsync(user);

            return Ok(new CurrentUserDto
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName,
                Role = roles.FirstOrDefault() ?? ""
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching current user");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/auth/change-password
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto model)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (model.NewPassword != model.ConfirmPassword)
                return BadRequest(new { error = "Паролҳо мувофиқ нестанд" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId!);
            if (user is null)
                return NotFound(new { error = "Корбар ёфт нашуд" });

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            _logger.LogInformation("Password changed for user {UserId}", userId);
            return Ok(new { message = "Парол бомуваффақият иваз шуд" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password");
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/auth/forgot-password
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto model)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);

            // Ҳамеша 200 баргардонем — то маълумоти корбарон ошкор нашавад
            if (user is null)
            {
                _logger.LogInformation("Forgot password requested for non-existent email: {Email}", model.Email);
                return Ok(new { message = "Агар ин email вуҷуд дошта бошад, нома фиристода шуд" });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetLink = $"{_config["Frontend:BaseUrl"]}/reset-password?token={encodedToken}&email={user.Email}";

            await _emailService.SendAsync(new EmailMessageDto
            {
                To = user.Email!,
                Subject = "Барқарорсозии парол — Online Courses",
                Body = $"""
                    <h2>Барқарорсозии парол</h2>
                    <p>Шумо барқарорсозии паролро дархост кардаед. Лутфан тугмаи зеринро пахш кунед:</p>
                    <a href="{resetLink}" style="padding:10px 20px;background:#4F46E5;color:white;border-radius:6px;text-decoration:none;">
                        Паролро барқарор созед
                    </a>
                    <p>Ин пайванд <strong>15 дақиқа</strong> амал мекунад.</p>
                    <p>Агар шумо ин дархостро накарда бошед — ин номаро нодида гиред.</p>
                """
            });

            _logger.LogInformation("Password reset email sent to {Email}", user.Email);
            return Ok(new { message = "Агар ин email вуҷуд дошта бошад, нома фиристода шуд" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing forgot-password for {Email}", model.Email);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // POST /api/auth/reset-password
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto model)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (model.NewPassword != model.ConfirmPassword)
                return BadRequest(new { error = "Паролҳо мувофиқ нестанд" });

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user is null)
                return BadRequest(new { error = "Корбар ёфт нашуд" });

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);

            if (!result.Succeeded)
            {
                _logger.LogWarning("Password reset failed for {Email}: {Errors}", model.Email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            _logger.LogInformation("Password successfully reset for {Email}", model.Email);
            return Ok(new { message = "Парол бомуваффақият иваз шуд" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting password for {Email}", model.Email);
            return StatusCode(500, new { error = "Хатогии дохилии сервер" });
        }
    }

    // ===== JWT GENERATOR =====
    private string GenerateJwtToken(ApplicationUser user, IList<string> roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(_config.GetValue<int>("Jwt:ExpiresInMinutes", 60));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
