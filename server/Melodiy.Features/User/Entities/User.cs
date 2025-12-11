namespace Melodiy.Features.User.Entities;

using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Common.Data.Entities;
using Melodiy.Features.User.Enums;

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;

[Index(nameof(Username), IsUnique = true)]
public class User : BaseEntity
{
    public int Id { get; init; }

    [MaxLength(50)]
    public string Username { get; init; } = string.Empty;

    [MaxLength(200)]
    public required string Salt { get; init; }

    [MaxLength(500)]
    public string? Avatar { get; set; }

    public UserRole Role { get; set; } = UserRole.Default;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

    public AuthenticationDetails AuthenticationDetails { get; set; } = null!;
}