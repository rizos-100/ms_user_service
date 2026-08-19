using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Caching;

public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisCacheService> _logger;
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        try
        {
            var valor = await _redis.GetDatabase().StringGetAsync(key);
            return valor.IsNullOrEmpty ? null : JsonSerializer.Deserialize<T>((string)valor!);
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Fallo leyendo del cache la llave {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default) where T : class
    {
        try
        {
            await _redis.GetDatabase().StringSetAsync(key, JsonSerializer.Serialize(value), ttl ?? DefaultTtl);
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Fallo escribiendo al cache la llave {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try { await _redis.GetDatabase().KeyDeleteAsync(key); }
        catch (Exception error) { _logger.LogWarning(error, "Fallo eliminando la llave {Key}", key); }
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default)
    {
        try
        {
            foreach (var nodo in _redis.GetEndPoints())
            {
                var servidor = _redis.GetServer(nodo);
                if (!servidor.IsConnected) continue;

                foreach (var llave in servidor.Keys(pattern: $"{prefix}*"))
                    await _redis.GetDatabase().KeyDeleteAsync(llave);
            }
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Fallo eliminando llaves con prefijo {Prefix}", prefix);
        }
    }
}
