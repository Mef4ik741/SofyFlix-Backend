using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Data.Models;

namespace SofyFlix.Auth.API.Services.Classes;

public class TokenService : ITokenService
{
    private IConfiguration _configuration;
    
    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<string> CreateAccessTokenAsync(User user, List<string> userRoles)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),

            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in userRoles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var secret = _configuration["JWT:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("JWT:SecretKey is not configured in appsettings.json");
        var issuer = _configuration["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer is not configured");
        var audience = _configuration["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience is not configured");

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var signingCred = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var securityToken = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: signingCred
        );

        return new JwtSecurityTokenHandler().WriteToken(securityToken);
    }

    public async Task<string> CreateEmailConfirmationTokenAsync(ClaimsPrincipal user)
    {
        var emailKey = _configuration.GetSection("JWT:EmailKey").Value;
        if (string.IsNullOrWhiteSpace(emailKey))
            throw new InvalidOperationException("JWT:EmailKey is not configured in appsettings.json");
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(emailKey));

        var signingCred = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256Signature);

        var issuer = _configuration["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer is not configured");
        var audience = _configuration["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience is not configured");

        var securityToken = new JwtSecurityToken(
            claims: user.Claims,
            expires: DateTime.UtcNow.AddMinutes(3),
            issuer: issuer,
            audience: audience,
            signingCredentials: signingCred);

        string tokenString = new JwtSecurityTokenHandler().WriteToken(securityToken);
        return tokenString;
    }
    
    public async Task<string> GetEmailFromToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();

        var securityToken = tokenHandler.ReadToken(token) as JwtSecurityToken;

        if (securityToken == null)
            throw new SecurityTokenException("Invalid token");

        var username = securityToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email);

        return username.Value;
    }

    
    public async Task<bool> ValidateEmailConfirmationTokenAsync(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var emailKey = _configuration.GetSection("JWT:EmailKey").Value;
        if (string.IsNullOrWhiteSpace(emailKey))
            throw new InvalidOperationException("JWT:EmailKey is not configured in appsettings.json");
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(emailKey));
        var issuer = _configuration["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer is not configured");
        var audience = _configuration["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience is not configured");
        
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = securityKey,
            ClockSkew = TimeSpan.Zero
        };
        
        var principal = await tokenHandler.ValidateTokenAsync(token, validationParameters);

        return principal.IsValid;
    }
}