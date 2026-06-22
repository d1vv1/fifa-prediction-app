using System.Security.Claims;
using System.Text;
using FIFA.Api.BackgroundJobs;
using FIFA.Api.Data;
using FIFA.Api.Models;
using FIFA.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1. Configure EF Core DB Context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<FifaDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2. Configure Dual-Authentication (Development JWT / Azure AD)
var authMode = builder.Configuration["AuthMode"] ?? "AzureAd";

var authBuilder = builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);

// Shared event handler for token validated event to auto-provision employees
var handleTokenValidated = async (TokenValidatedContext context) =>
{
    var claimsPrincipal = context.Principal;
    if (claimsPrincipal == null) return;

    var dbContext = context.HttpContext.RequestServices.GetRequiredService<FifaDbContext>();
    var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
    
    var objectId = claimsPrincipal.FindFirst("oid")?.Value 
                   ?? claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var email = claimsPrincipal.FindFirst("preferred_username")?.Value 
                ?? claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value 
                ?? claimsPrincipal.FindFirst(ClaimTypes.Name)?.Value;
    var displayName = claimsPrincipal.FindFirst("name")?.Value 
                      ?? claimsPrincipal.FindFirst(ClaimTypes.GivenName)?.Value;

    if (string.IsNullOrEmpty(objectId) || string.IsNullOrEmpty(email))
    {
        return;
    }

    email = email.Trim().ToLowerInvariant();
    displayName = string.IsNullOrEmpty(displayName) ? email.Split('@')[0] : displayName.Trim();

    // Check if admin email
    var seedAdmins = configuration.GetSection("AdminSettings:SeedAdminEmails").Get<string[]>() ?? Array.Empty<string>();
    bool isAdmin = seedAdmins.Any(e => string.Equals(e.Trim(), email, StringComparison.OrdinalIgnoreCase));

    var employee = await dbContext.Employees.FirstOrDefaultAsync(e => e.EntraObjectId == objectId);
    if (employee == null)
    {
        employee = new Employee
        {
            EntraObjectId = objectId,
            Email = email,
            DisplayName = displayName,
            IsAdmin = isAdmin,
            AvatarUrl = $"https://api.dicebear.com/7.x/initials/svg?seed={Uri.EscapeDataString(displayName)}",
            CreatedAt = DateTimeOffset.UtcNow
        };
        await dbContext.Employees.AddAsync(employee);
    }
    else
    {
        // Sync attributes if they changed
        employee.Email = email;
        employee.DisplayName = displayName;
        
        // If config changes, update their Admin status
        if (employee.IsAdmin != isAdmin)
        {
            employee.IsAdmin = isAdmin;
        }
    }
    await dbContext.SaveChangesAsync();
};

if (string.Equals(authMode, "Development", StringComparison.OrdinalIgnoreCase))
{
    var jwtKey = builder.Configuration["DevJwtKey"] ?? "ThisIsADevelopmentKeyForFifaApp2026ThatIsLongEnough!MustBe64Chars!!";
    
    authBuilder.AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "FIFA.DevAuth",
            ValidateAudience = true,
            ValidAudience = "FIFA.App",
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuerSigningKey = true
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = handleTokenValidated
        };
    });
}
else
{
    // Azure AD Authentication
    authBuilder.AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
    
    builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = handleTokenValidated
        };
    });
}

builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();

// 3. Configure CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// 4. Register Custom Services
builder.Services.AddHttpClient<IFootballDataProvider, FootballDataOrgProvider>();
builder.Services.AddScoped<IScoringService, ScoringService>();
builder.Services.AddScoped<IMatchService, MatchService>();

// 5. Register Background Sync Job
builder.Services.AddHostedService<MatchSyncService>();

builder.Services.AddControllers();

var app = builder.Build();

// Enable routing, CORS, Auth, and controllers in the correct order
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program class visible for integration tests if needed
public partial class Program { }
