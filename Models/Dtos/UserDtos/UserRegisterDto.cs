namespace ApiEcommerce.Models.Dtos.UserDtos;

public class UserRegisterDto
{
    public string Id { get; set; } = string.Empty;
    public required string Name { get; set; }
    public required string UserName { get; set; }
    public string? Password { get; set; }
    public string? Role { get; set; }
}
