using System.Text;
using ApiEcommerce.Constants;
using ApiEcommerce.Data;
using ApiEcommerce.Mappings;
using ApiEcommerce.Models;
using ApiEcommerce.Repository;
using ApiEcommerce.Repository.Interfaces;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Mapster;
using MapsterMapper;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Conexión SQL local docker: "DbConnection": "Server=localhost,14330;Database=ApiEcommerce;User ID=sa;Password=MyStrongPass123;TrustServerCertificate=true;MultipleActiveResultSets=true"
// Conexión Azure SQL Database: "DbConnection": "Server=api-ecommerce-server.database.windows.net,1433;Initial Catalog=database_ApiEcommerce;Persist Security Info=False;User ID=api-ecommerce-server-web;Password=Frannba95!;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
var dbConnectionString = builder.Configuration.GetConnectionString("DbConnection");
// builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(dbConnectionString));
// Seed data into the database when the application starts
// dotnet ef database drop
// dotnet ef database update
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(dbConnectionString)
    .UseSeeding((context, _) =>
    {
        var appContext = context as ApplicationDbContext;
        if (appContext != null)
        {
            DataSeeder.SeedData(appContext);
        }
    })
);

builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

var mappingConfig = TypeAdapterConfig.GlobalSettings;
mappingConfig.Scan(typeof(Program).Assembly);
builder.Services.AddSingleton(mappingConfig);
builder.Services.AddScoped<IMapper, ServiceMapper>();

// ASP.NET Core Identity: Proporciona funcionalidades de autenticación y autorización, incluyendo gestión de usuarios, roles y tokens.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var secretKey = builder.Configuration.GetValue<string>("ApiSettings:SecretKey");
if (string.IsNullOrEmpty(secretKey))
{
    throw new InvalidOperationException("La clave secreta no está configurada en appsettings.json.");
}
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Desactiva la exigencia de HTTPS para el token (solo para desarrollo)
    options.SaveToken = true; // Guarda el token en el contexto de la solicitud
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, // Valida la clave de firma del token
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)), // Clave secreta para validar la firma del token
        ValidateIssuer = false, // No valida el emisor del token
        ValidateAudience = false, // Valida la audiencia del token
        ValidateLifetime = true, // Valida la expiración del token
        RoleClaimType = "role",
    };
});

builder.Services.AddControllers(options =>
{

    options.CacheProfiles.Add(CacheProfiles.Default10Sec, CacheProfiles.Default10SecProfile);
    options.CacheProfiles.Add(CacheProfiles.Default20Sec, CacheProfiles.Default20SecProfile);
});

builder.Services.AddSwaggerGen(
    options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "Ingresa únicamente el token JWT generado por el endpoint de login.",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Version = "v1",
            Title = "API Ecommerce",
            Description = "API para gestionar productos y usuarios",
            TermsOfService = new Uri("http://example.com/terms"),
            Contact = new OpenApiContact
            {
                Name = "Francisco Bails",
                Url = new Uri("https://franciscobails.com.ar")
            },
            License = new OpenApiLicense
            {
                Name = "Licencia de uso",
                Url = new Uri("http://example.com/license")
            }
        });
        options.SwaggerDoc("v2", new OpenApiInfo
        {
            Version = "v2",
            Title = "API Ecommerce V2",
            Description = "API para gestionar productos y usuarios",
            TermsOfService = new Uri("http://example.com/terms"),
            Contact = new OpenApiContact
            {
                Name = "Francisco Bails",
                Url = new Uri("https://franciscobails.com.ar")
            },
            License = new OpenApiLicense
            {
                Name = "Licencia de uso",
                Url = new Uri("http://example.com/license")
            }
        });
    }
);

// Versioning: Permite tener diferentes versiones de la API, lo que facilita la evolución de la misma sin afectar a los clientes existentes.
var apiVersioningBuilder = builder.Services.AddApiVersioning(options =>
{
    options.AssumeDefaultVersionWhenUnspecified = true; // Asume la versión por defecto si no se especifica ninguna
    options.DefaultApiVersion = new ApiVersion(1, 0); // Establece la versión por defecto de la API
    options.ReportApiVersions = true; // Informa a los clientes sobre las versiones disponibles de la API
    // options.ApiVersionReader = ApiVersionReader.Combine(
    //     new QueryStringApiVersionReader("api-version"), // Permite especificar la versión de la API en la cadena de consulta (?api-version=1.0)
    //     new HeaderApiVersionReader("X-Version"), // Permite especificar la versión de la API en el encabezado (X-Version: 1.0)
    //     new MediaTypeApiVersionReader("ver") // Permite especificar la versión de la API en el tipo de medio (Content-Type: application/json; ver=1.0)
    // );
}).AddMvc();
apiVersioningBuilder.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV"; // Formato del nombre del grupo de versiones (ejemplo: v1, v2)
    options.SubstituteApiVersionInUrl = true; // Sustituye la versión de la API en la URL (/api/v1/...)
});
apiVersioningBuilder.AddOpenApi(options =>
{
    options.Document.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Description = "Ingresa únicamente el token JWT generado por el endpoint de login.",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });

        return Task.CompletedTask;
    });

    options.Document.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var obsolete = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<ObsoleteAttribute>()
            .FirstOrDefault();

        if (obsolete is not null)
        {
            operation.Deprecated = true;

            var message = obsolete.Message?.Trim();
            if (!string.IsNullOrEmpty(message))
            {
                operation.Description = string.IsNullOrWhiteSpace(operation.Description)
                    ? message
                    : $"{operation.Description}\n\n{message}";
            }
        }

        return Task.CompletedTask;
    });
});

// CORS: Sirve para poder comunicar el backend con el frontend, ya que están en dominios diferentes. 
// Esto permite que el frontend pueda hacer peticiones al backend sin problemas de seguridad.
builder.Services.AddCors(options =>
{
    options.AddPolicy(PolicyNames.AllowSpecificOrigin, builder =>
    {
        builder.WithOrigins("http://localhost:3000").AllowAnyMethod().AllowAnyHeader();
    });
});

builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024 * 1024; // Configura el tamaño máximo del cuerpo de la respuesta en 1 MB
    options.UseCaseSensitivePaths = true; // Configura la caché para que distinga entre mayúsculas y minúsculas en las rutas
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ApiEcommerce v1");
        options.SwaggerEndpoint("/openapi/v2.json", "ApiEcommerce v2");
    });

    app.MapScalarApiReference(options =>
    {
        options
            .AddDocument("v1", "ApiEcommerce v1", "openapi/v1.json", isDefault: true)
            .AddDocument("v2", "ApiEcommerce v2", "openapi/v2.json");
    });
}

app.UseStaticFiles(); // Habilita el uso de archivos estáticos (como imágenes, CSS, JS) desde la carpeta wwwroot

app.UseHttpsRedirection();

app.UseCors(PolicyNames.AllowSpecificOrigin); // Habilita CORS para todas las rutas del backend

app.UseAuthentication(); // Habilita la autenticación antes de la autorización

app.UseAuthorization();

app.UseResponseCaching(); // Habilita la caché de respuestas para todas las rutas del backend

app.MapControllers();

app.Run();
