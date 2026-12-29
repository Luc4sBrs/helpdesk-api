using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Users;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using HelpDesk.Api.Models;
using HelpDesk.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Services;

public class UserService(
    HelpDeskDbContext context,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IUserService
{
    public async Task<UserResponse> RegisterAsync(
        UserRegisterRequest request,
        UserContext? currentUser,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("O nome é obrigatório.");

        var email = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email))
            throw new ValidationException("O e-mail é obrigatório.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new ValidationException("A senha deve ter no mínimo 6 caracteres.");

        if (request.Role == UserRole.Admin && currentUser?.IsAdmin != true)
            throw new ForbiddenException("Somente administradores podem cadastrar administradores.");

        if (!Enum.IsDefined(request.Role))
            throw new ValidationException("Perfil inválido. Valores: User, Admin.");

        if (await context.Users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new ConflictException("Já existe um usuário cadastrado com este e-mail.");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = request.Role,
            IsActive = true
        };

        context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    public async Task<LoginResponse> LoginAsync(
        UserLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !user.IsActive || !passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Credenciais inválidas ou usuário inativo.");

        return tokenService.GenerateLoginResponse(user);
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(
        UserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin(currentUser);

        return await context.Users.AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new UserResponse
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role,
                IsActive = u.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<UserResponse> GetByIdAsync(
        Guid id,
        UserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAdmin && currentUser.UserId != id)
            throw new ForbiddenException("Você não tem permissão para consultar este usuário.");

        var user = await FindUserAsync(id, cancellationToken);
        return ToResponse(user);
    }

    public async Task<UserResponse> UpdateAsync(
        Guid id,
        UserUpdateRequest request,
        UserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage(currentUser, id);
        var user = await FindUserAsync(id, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("O nome é obrigatório.");

        var email = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email))
            throw new ValidationException("O e-mail é obrigatório.");

        if (await context.Users.AnyAsync(u => u.Email == email && u.Id != id, cancellationToken))
            throw new ConflictException("Já existe um usuário cadastrado com este e-mail.");

        if (request.Role.HasValue && !currentUser.IsAdmin)
            throw new ForbiddenException("Somente administradores podem alterar o perfil de acesso.");

        if (request.Role.HasValue && !Enum.IsDefined(request.Role.Value))
            throw new ValidationException("Perfil inválido. Valores: User, Admin.");

        if (!string.IsNullOrWhiteSpace(request.Password) && request.Password.Length < 6)
            throw new ValidationException("A senha deve ter no mínimo 6 caracteres.");

        user.Name = request.Name.Trim();
        user.Email = email;

        if (request.Role.HasValue)
            user.Role = request.Role.Value;

        if (!string.IsNullOrWhiteSpace(request.Password))
            user.PasswordHash = passwordHasher.Hash(request.Password);

        await context.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    public async Task DeactivateAsync(
        Guid id,
        UserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin(currentUser);

        if (currentUser.UserId == id)
            throw new ValidationException("Você não pode desativar sua própria conta.");

        var user = await FindUserAsync(id, cancellationToken);
        user.IsActive = false;

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> FindUserAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Users.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException($"Usuário {id} não encontrado.");
    }

    private static void EnsureAdmin(UserContext user)
    {
        if (!user.IsAdmin)
            throw new ForbiddenException("Ação restrita a administradores.");
    }

    private static void EnsureCanManage(UserContext user, Guid targetUserId)
    {
        if (!user.IsAdmin && user.UserId != targetUserId)
            throw new ForbiddenException("Você não tem permissão para alterar este usuário.");
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static UserResponse ToResponse(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role,
        IsActive = user.IsActive
    };
}
