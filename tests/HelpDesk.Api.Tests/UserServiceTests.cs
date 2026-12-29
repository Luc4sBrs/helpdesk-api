using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.DTOs.Users;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Services;
using HelpDesk.Api.Tests.Helpers;
using Xunit;

namespace HelpDesk.Api.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task Register_Login_EDesativar_FuncionamCorretamente()
    {
        await using var db = TestData.CreateDbContext();
        var (_, _, admin) = await TestData.SeedUsersAsync(db);
        var service = CreateService(db);

        var created = await service.RegisterAsync(new UserRegisterRequest
        {
            Name = "Novo Usuário", Email = "NOVO@TEST.COM", Password = "senha123"
        }, currentUser: null);

        Assert.Equal(UserRole.User, created.Role);
        Assert.True(created.IsActive);
        Assert.Equal("novo@test.com", created.Email);

        var login = await service.LoginAsync(new UserLoginRequest
        {
            Email = "novo@test.com", Password = "senha123"
        });
        Assert.Equal(created.Id.ToString(),
            new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler()
                .ReadJwtToken(login.AccessToken).Claims
                .First(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier).Value);

        await service.DeactivateAsync(created.Id, TestData.Context(admin));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.LoginAsync(new UserLoginRequest
        {
            Email = "novo@test.com", Password = "senha123"
        }));
    }

    [Fact]
    public async Task Register_EmailDuplicado_LancaConflict()
    {
        await using var db = TestData.CreateDbContext();
        await TestData.SeedUsersAsync(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(new UserRegisterRequest
        {
            Name = "Outro", Email = "OWNER@TEST.COM", Password = "senha123"
        }, currentUser: null));
    }

    [Fact]
    public async Task Register_UsuarioComumNaoPodeCriarAdmin()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.RegisterAsync(new UserRegisterRequest
        {
            Name = "Falso Admin", Email = "falso@test.com", Password = "senha123", Role = UserRole.Admin
        }, TestData.Context(owner)));
    }

    [Fact]
    public async Task Login_SenhaIncorreta_LancaUnauthorized()
    {
        await using var db = TestData.CreateDbContext();
        await TestData.SeedUsersAsync(db);

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService(db).LoginAsync(
            new UserLoginRequest { Email = "owner@test.com", Password = "errada" }));
    }

    [Fact]
    public async Task GetAll_SomenteAdmin()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, admin) = await TestData.SeedUsersAsync(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAllAsync(TestData.Context(owner)));
        Assert.Equal(3, (await service.GetAllAsync(TestData.Context(admin))).Count);
    }

    [Fact]
    public async Task Update_UsuarioComumNaoPodeAlterarProprioPerfil()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(owner.Id, new UserUpdateRequest
        {
            Name = "Owner", Email = "owner@test.com", Role = UserRole.Admin
        }, TestData.Context(owner)));
    }

    [Fact]
    public async Task Update_UsuarioComumNaoPodeAlterarOutroUsuario()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, _) = await TestData.SeedUsersAsync(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(db).UpdateAsync(other.Id,
            new UserUpdateRequest { Name = "Hack", Email = "other@test.com" }, TestData.Context(owner)));
    }

    [Fact]
    public async Task Deactivate_AdminNaoPodeDesativarAPropriaConta()
    {
        await using var db = TestData.CreateDbContext();
        var (_, _, admin) = await TestData.SeedUsersAsync(db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService(db).DeactivateAsync(admin.Id, TestData.Context(admin)));
    }

    private static UserService CreateService(HelpDesk.Api.Data.HelpDeskDbContext db)
        => new(db, new PasswordHasher(), new TokenService(Microsoft.Extensions.Options.Options.Create(
            new HelpDesk.Api.Settings.JwtSettings
            {
                Issuer = "HelpDesk.Api",
                Audience = "HelpDesk.Api.Clients",
                Key = "helpdesk-test-secret-key-with-at-least-32-bytes"
            })));
}
