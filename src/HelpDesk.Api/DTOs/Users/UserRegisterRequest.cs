using System.ComponentModel.DataAnnotations;
using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Users;

public class UserRegisterRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [MaxLength(100, ErrorMessage = "O nome deve ter no máximo 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Somente administradores autenticados podem registrar outros administradores.</summary>
    public UserRole Role { get; set; } = UserRole.User;
}
