using System;

namespace ApiEcommerce.Models.Dtos.UserDtos;

public class UserLoginResponseDto
{
    // Se reemplaza por Identity de ASP.NET Core
    // public UserRegisterDto? User { get; set; }
    public UserDataDto? User { get; set; }
    public string? Token { get; set; }
    public string? Message { get; set; }
}
