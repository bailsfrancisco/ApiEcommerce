using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Constants;

public class CacheProfiles
{
    public const string Default10Sec = "Default10Sec";
    public const string Default20Sec = "Default20Sec";
    public static readonly CacheProfile Default10SecProfile = new CacheProfile
    {
        Duration = 10, // Duración de la caché en segundos
    };
    public static readonly CacheProfile Default20SecProfile = new CacheProfile
    {
        Duration = 20, // Duración de la caché en segundos
    };
}
