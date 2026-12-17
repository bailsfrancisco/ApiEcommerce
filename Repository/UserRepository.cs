using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ApiEcommerce.Data;
using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos.UserDtos;
using ApiEcommerce.Repository.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ApiEcommerce.Repository;

public class UserRepository : IUserRepository
{
    public readonly ApplicationDbContext _applicationDbContext;
    private string? secretKey;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IMapper _mapper;


    public UserRepository(ApplicationDbContext applicationDbContext, IConfiguration configuration, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IMapper mapper)
    {
        _applicationDbContext = applicationDbContext;
        secretKey = configuration.GetValue<string>("ApiSettings:SecretKey");
        _userManager = userManager;
        _roleManager = roleManager;
        _mapper = mapper;
    }

    public ApplicationUser? GetUser(string id)
    {
        return _applicationDbContext.ApplicationUsers.FirstOrDefault(us => us.Id == id);
    }

    public ICollection<ApplicationUser> GetUsers()
    {
        return _applicationDbContext.ApplicationUsers.OrderBy(us => us.UserName).ToList();
    }

    public bool IsUniqueUser(string userName)
    {
        return !_applicationDbContext.Users.Any(us => us.UserName.ToLower().Trim() == userName.ToLower().Trim());
    }

    public async Task<UserLoginResponseDto> Login(LoginUserDto loginUserDto)
    {
        // Verifico username no null ni vacío
        if (string.IsNullOrEmpty(loginUserDto.Username))
        {
            return new UserLoginResponseDto()
            {
                Token = string.Empty,
                User = null,
                Message = "El username es requerido"
            };
        }

        // Busco usuario en DB por username
        var user = await _applicationDbContext.ApplicationUsers.FirstOrDefaultAsync<ApplicationUser>(us => us.UserName != null && us.UserName.ToLower().Trim() == loginUserDto.Username.ToLower().Trim());
        if (user == null)
        {
            return new UserLoginResponseDto()
            {
                Token = string.Empty,
                User = null,
                Message = "Username no encontrado"
            };
        }

        if (loginUserDto.Password == null || string.IsNullOrWhiteSpace(loginUserDto.Password))
        {
            return new UserLoginResponseDto()
            {
                Token = string.Empty,
                User = null,
                Message = "Password es requerido"
            };
        }

        bool isPasswordValid = await _userManager.CheckPasswordAsync(user, loginUserDto.Password);
        if (!isPasswordValid)
        {
            return new UserLoginResponseDto()
            {
                Token = string.Empty,
                User = null,
                Message = "Credenciales incorrectas"
            };
        }

        // Se reemplaza por Identity de ASP.NET Core // Valido password con Bcrypt
        // if (!BCrypt.Net.BCrypt.Verify(loginUserDto.Password, user.Password))
        // {
        //     return new UserLoginResponseDto()
        //     {
        //         Token = string.Empty,
        //         User = null,
        //         Message = "Credenciales incorrectas"
        //     };
        // }

        // Generando JWT (Json Web Token)
        var handlerToken = new JwtSecurityTokenHandler();
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("SecretKey no está configurada");
        }

        var roles = await _userManager.GetRolesAsync(user);

        var key = Encoding.UTF8.GetBytes(secretKey);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            // Se reemplaza por Identity de ASP.NET Core
            // Subject = new ClaimsIdentity(new []
            // {
            //     new Claim("id", user.Id.ToString()), 
            //     new Claim("username", user.UserName.ToString()), 
            //     new Claim(ClaimTypes.Role, user.Role ?? string.Empty), 
            // }),
            Subject = new ClaimsIdentity(new []
            {
                new Claim("id", user.Id.ToString()), 
                new Claim("username", user.UserName ?? string.Empty), 
                new Claim(ClaimTypes.Role, roles.FirstOrDefault() ?? string.Empty), 
            }),
            Expires = DateTime.UtcNow.AddHours(2), // duración de 2hs
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = handlerToken.CreateToken(tokenDescriptor);
        return new UserLoginResponseDto()
        {
            Token = handlerToken.WriteToken(token),
            User = _mapper.Map<UserDataDto>(user),
            // Se reemplaza por Identity de ASP.NET Core
            // User = new UserRegisterDto()
            // {
            //     UserName = user.UserName,
            //     Password = user.Password ?? string.Empty,
            //     Name = user.Name ?? string.Empty,
            //     Role = user.Role,
            // },
            Message = "Usuario logueado correctamente!"
        };
    }

    public async Task<UserDataDto> Register(CreateUserDto createUserDto)
    {
        if (string.IsNullOrEmpty(createUserDto.Username))
        {
            throw new ArgumentNullException("El username es requerido");
        }

        if (createUserDto.Password == null || string.IsNullOrWhiteSpace(createUserDto.Password))
        {
            throw new ArgumentNullException("El password es requerido");
        }

        var user = new ApplicationUser
        {
            UserName = createUserDto.Username,
            NormalizedUserName = createUserDto.Username.ToUpper(),
            Email = createUserDto.Username, // Assuming email is the same as username
            NormalizedEmail = createUserDto.Username.ToUpper(), // Assuming email is the same as username
            Name = createUserDto.Name,
        };

        var result = await _userManager.CreateAsync(user, createUserDto.Password);
        if (!result.Succeeded)
        {
            throw new ApplicationException($"Error al registrar el usuario: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        var userRole = createUserDto.Role ?? "User"; // Default role if not provided
        var roleExists = await _roleManager.RoleExistsAsync(userRole);
        if (!roleExists)
        {
            await _roleManager.CreateAsync(new IdentityRole(userRole));
        }
        await _userManager.AddToRoleAsync(user, userRole);

        // var createdUser = _applicationDbContext.ApplicationUsers.FirstOrDefault(u => u.UserName == createUserDto.Username);
        var createdUser = await _userManager.FindByNameAsync(createUserDto.Username);

        return _mapper.Map<UserDataDto>(createdUser);

        // Se reemplaza por Identity de ASP.NET Core
        // var encryptedPassword = BCrypt.Net.BCrypt.HashPassword(createUserDto.Password);
        // var user = new User
        // {
        //     Name = createUserDto.Name,
        //     UserName = createUserDto.Username ?? "Sin userName",
        //     Password = encryptedPassword,
        //     Role = createUserDto.Role,
        // };
        // _applicationDbContext.Users.Add(user);
        // await _applicationDbContext.SaveChangesAsync();
        // return user;
    }
}
