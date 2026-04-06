using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MonitoringDashboard.Api.DTOs;

namespace MonitoringDashboard.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private sealed record AuthUser(string Username, string Password, string Role);

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<AuthResponse> Login([FromBody] LoginRequest request)
    {
        var users = _configuration.GetSection("Auth:Users")
            .GetChildren()
            .Select(section => new AuthUser(
                section.GetValue<string>("Username") ?? string.Empty,
                section.GetValue<string>("Password") ?? string.Empty,
                section.GetValue<string>("Role") ?? "Viewer"))
            .Where(user => !string.IsNullOrWhiteSpace(user.Username) &&
                           !string.IsNullOrWhiteSpace(user.Password))
            .ToList();

        if (users.Count == 0)
        {
            var fallbackUsername = _configuration.GetValue<string>("Auth:Username");
            var fallbackPassword = _configuration.GetValue<string>("Auth:Password");
            if (!string.IsNullOrWhiteSpace(fallbackUsername) &&
                !string.IsNullOrWhiteSpace(fallbackPassword))
            {
                users.Add(new AuthUser(fallbackUsername, fallbackPassword, "Admin"));
            }
        }

        var issuer = _configuration.GetValue<string>("Jwt:Issuer");
        var audience = _configuration.GetValue<string>("Jwt:Audience");
        var signingKey = _configuration.GetValue<string>("Jwt:SigningKey");
        var expiresMinutes = _configuration.GetValue<int>("Jwt:ExpiresMinutes");

        if (users.Count == 0 ||
            string.IsNullOrWhiteSpace(signingKey) ||
            string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(audience))
        {
            return StatusCode(500, "Auth configuration is missing.");
        }

        var user = users.FirstOrDefault(u =>
            string.Equals(request.Username, u.Username, StringComparison.Ordinal) &&
            string.Equals(request.Password, u.Password, StringComparison.Ordinal));

        if (user is null)
        {
            return Unauthorized();
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, request.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(expiresMinutes <= 0 ? 120 : expiresMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        var tokenValue = new JwtSecurityTokenHandler().WriteToken(token);
        return Ok(new AuthResponse
        {
            AccessToken = tokenValue,
            ExpiresInSeconds = (int)TimeSpan.FromMinutes(expiresMinutes <= 0 ? 120 : expiresMinutes).TotalSeconds
        });
    }
}
