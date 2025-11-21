namespace Melodiy.Features.Authentication.Entities;

using Melodiy.Features.Common.Data.Entities;
using Melodiy.Features.User.Entities;

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;

[Index(nameof(Token), IsUnique = true)]
[Index(nameof(UserId))]
public class RefreshToken : BaseEntity
{
    public int Id { get; init; }

    [MaxLength(500)]
    public string Token { get; init; } = string.Empty;

    public DateTime Expires { get; init; }

    [MaxLength(500)]
    public string? UserAgent { get; init; }

    public int UserId { get; init; }
    
    public User? User { get; set; }
}