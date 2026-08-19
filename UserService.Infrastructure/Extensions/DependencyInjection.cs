using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using UserService.Application.Interfaces;
using UserService.Application.Services;
using UserService.Domain.Repositories;
using UserService.Infrastructure.Caching;
using UserService.Infrastructure.Persistence;
using UserService.Infrastructure.Repositories;

namespace UserService.Infrastructure.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<UserDbContext>(opciones =>
            opciones.UseMySQL(config.GetConnectionString("Default")!));

        services.AddScoped<IUserRepository, UserRepository>();

        var conexionRedis = config.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var opciones = ConfigurationOptions.Parse(conexionRedis);
            opciones.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(opciones);
        });
        services.AddScoped<ICacheService, RedisCacheService>();

        services.AddScoped<UsersService>();

        return services;
    }
}
