using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Users;

namespace HelpDesk.Api.Interfaces;

public interface IUserService
{
    Task<UserResponse> RegisterAsync(
        UserRegisterRequest request,
        UserContext? currentUser,
        CancellationToken cancellationToken = default);

    Task<LoginResponse> LoginAsync(
        UserLoginRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserResponse>> GetAllAsync(
        UserContext currentUser,
        CancellationToken cancellationToken = default);

    Task<UserResponse> GetByIdAsync(
        Guid id,
        UserContext currentUser,
        CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateAsync(
        Guid id,
        UserUpdateRequest request,
        UserContext currentUser,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        Guid id,
        UserContext currentUser,
        CancellationToken cancellationToken = default);
}
