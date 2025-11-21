namespace Melodiy.Features.Authentication.Entities;

using Melodiy.Features.Common.Data.Entities;
using Melodiy.Features.User.Entities;

using System.ComponentModel.DataAnnotations;

public class AuthenticationDetails : BaseEntity
{
    [Key]
    public int UserId { get; init; }

    [MaxLength(200)]
    public string Salt { get; init; } = string.Empty;

    [MaxLength(500)]
    public string Verifier { get; init; } = string.Empty;

    public User? User { get; set; }
}
