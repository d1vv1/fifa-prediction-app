using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FIFA.Api.Data;
using FIFA.Api.DTOs;
using FIFA.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FIFA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly FifaDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        FifaDbContext dbContext,
        IConfiguration configuration,
        ILogger<AuthController> logger)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("dev-login")]
    public async Task<IActionResult> DevLogin([FromBody] DevLoginRequest request)
    {
        var authMode = _configuration["AuthMode"] ?? "AzureAd";
        if (!string.Equals(authMode, "Development", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { Message = "Development login is only available when AuthMode is set to 'Development'." });
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { Message = "Email is required." });
        }

        string email = request.Email.Trim().ToLowerInvariant();
        string displayName = string.IsNullOrWhiteSpace(request.DisplayName) 
            ? email.Split('@')[0] 
            : request.DisplayName.Trim();

        // Generate deterministic GUID based on email for stable dev identity
        string entraObjectId = GetDeterministicGuidString(email);

        // Check if admin email
        var seedAdmins = _configuration.GetSection("AdminSettings:SeedAdminEmails").Get<string[]>() ?? Array.Empty<string>();
        bool isAdmin = seedAdmins.Any(e => string.Equals(e.Trim(), email, StringComparison.OrdinalIgnoreCase));

        // Auto-provision user in DB
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(e => e.EntraObjectId == entraObjectId);
        if (employee == null)
        {
            employee = new Employee
            {
                EntraObjectId = entraObjectId,
                Email = email,
                DisplayName = displayName,
                IsAdmin = isAdmin,
                AvatarUrl = $"https://api.dicebear.com/7.x/initials/svg?seed={Uri.EscapeDataString(displayName)}",
                CreatedAt = DateTimeOffset.UtcNow
            };
            await _dbContext.Employees.AddAsync(employee);
        }
        else
        {
            // Sync attributes
            employee.DisplayName = displayName;
            employee.Email = email;
            employee.IsAdmin = isAdmin; // Update admin status based on config
        }
        await _dbContext.SaveChangesAsync();

        // Create JWT token
        var jwtKey = _configuration["DevJwtKey"] ?? "ThisIsADevelopmentKeyForFifaApp2026ThatIsLongEnough!MustBe64Chars!!";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        
        var expires = DateTimeOffset.UtcNow.AddDays(7);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, entraObjectId),
            new("oid", entraObjectId),
            new("preferred_username", email),
            new("name", displayName),
            new(ClaimTypes.Role, isAdmin ? "Admin" : "Employee")
        };

        var token = new JwtSecurityToken(
            issuer: "FIFA.DevAuth",
            audience: "FIFA.App",
            claims: claims,
            expires: expires.DateTime,
            signingCredentials: creds);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new DevLoginResponse(tokenString, expires));
    }

    private static string GetDeterministicGuidString(string input)
    {
        using var md5 = MD5.Create();
        byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
        return new Guid(hash).ToString();
    }
}
