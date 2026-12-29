using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HelpDesk.Api.Models;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Services;
using HelpDesk.Api.Settings;
using Microsoft.Extensions.Options;
using Xunit;

namespace HelpDesk.Api.Tests;

public class TokenServiceTests
{
    private static TokenService CreateService(string key = "helpdesk-test-secret-key-with-at-least-32-bytes")
        => new(Options.Create(new JwtSettings
        {
            Issuer = "HelpDesk.Api",
            Audience = "HelpDesk.Api.Clients",
            Key = key,
            ExpirationMinutes = 30
        }));

    [Fact]
    public void GenerateLoginResponse_EmiteTokenComClaimsDeIdentidadeERole()
    {
        var user = new User
        {
            Id = Guid.NewGuid(), Name = "Admin", Email = "admin@test.com", Role = UserRole.Admin
        };

        var response = CreateService().GenerateLoginResponse(user);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);

        Assert.Equal("Bearer", response.TokenType);
        Assert.True(response.ExpiresAt > DateTime.UtcNow);
        Assert.Equal(user.Id.ToString(), token.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("Admin", token.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal(user.Email, token.Claims.First(c => c.Type == ClaimTypes.Email).Value);
    }

    [Fact]
    public void GenerateLoginResponse_ChaveCurta_LancaExcecao()
    {
        var user = new User { Id = Guid.NewGuid(), Name = "User", Email = "user@test.com" };

        Assert.Throws<InvalidOperationException>(() => CreateService("curta").GenerateLoginResponse(user));
    }
}
