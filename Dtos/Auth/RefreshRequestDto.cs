using System.ComponentModel.DataAnnotations;
namespace BasicAPI.Dtos.Auth;
public class RefreshRequestDto
{
    [Required(ErrorMessage = "Refresh token không được để trống.")]
    public string RefreshToken { get; set; } = string.Empty;
    
}