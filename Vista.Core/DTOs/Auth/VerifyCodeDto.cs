namespace Vista.Core.DTOs.Auth;

public class VerifyCodeRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}
