using System.Text.RegularExpressions;
using UserService.Application.DTOs;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Exceptions;
using UserService.Domain.Repositories;

namespace UserService.Application.Services;

public class UsersService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly IUserRepository _repository;
    private readonly ICacheService _cache;

    public UsersService(IUserRepository repository, ICacheService cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var correo = ValidateEmail(request.Email);

        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new DomainException("El nombre no puede estar vacío.");
        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new DomainException("El apellido no puede estar vacío.");

        if (await _repository.ExistsByEmailAsync(correo, ct))
            throw new DuplicateEmailException(correo);

        var usuario = new User
        {
            Id = Guid.NewGuid(),
            Email = correo,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(usuario, ct);
        await _repository.SaveChangesAsync(ct);

        await _cache.RemoveByPrefixAsync("users:list", ct);

        return Map(usuario);
    }

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var claveCache = $"users:{id}";

        var enCache = await _cache.GetAsync<UserResponse>(claveCache, ct);
        if (enCache is not null) return enCache;

        var usuario = await _repository.GetByIdAsync(id, ct)
                   ?? throw new UserNotFoundException(id);

        var respuesta = Map(usuario);
        await _cache.SetAsync(claveCache, respuesta, CacheTtl, ct);

        return respuesta;
    }

    public async Task<PagedResult<UserResponse>> GetPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var usuarios = await _repository.GetPagedAsync(page, pageSize, ct);
        var total = await _repository.CountAsync(ct);

        return new PagedResult<UserResponse>(usuarios.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<UserResponse> UpdateProfileAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var usuario = await _repository.GetByIdAsync(id, ct) ?? throw new UserNotFoundException(id);

        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new DomainException("El nombre no puede estar vacío.");
        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new DomainException("El apellido no puede estar vacío.");

        usuario.FirstName = request.FirstName.Trim();
        usuario.LastName = request.LastName.Trim();
        usuario.UpdatedAt = DateTime.UtcNow;

        _repository.Update(usuario);
        await _repository.SaveChangesAsync(ct);

        await InvalidateCacheAsync(id, ct);

        return Map(usuario);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var usuario = await _repository.GetByIdAsync(id, ct) ?? throw new UserNotFoundException(id);

        if (usuario.Status == UserStatus.Deactivated)
            throw new DomainException("El usuario ya está dado de baja.");

        usuario.Status = UserStatus.Deactivated;
        usuario.UpdatedAt = DateTime.UtcNow;

        _repository.Update(usuario);
        await _repository.SaveChangesAsync(ct);

        await InvalidateCacheAsync(id, ct);
    }

    private async Task InvalidateCacheAsync(Guid id, CancellationToken ct)
    {
        await _cache.RemoveAsync($"users:{id}", ct);
        await _cache.RemoveByPrefixAsync("users:list", ct);
    }

    private static string ValidateEmail(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new DomainException("El email no puede estar vacío.");

        var normalizado = input.Trim().ToLowerInvariant();

        if (normalizado.Length > 254)
            throw new DomainException("El email excede la longitud máxima permitida.");
        if (!EmailRegex.IsMatch(normalizado))
            throw new DomainException($"El email '{input}' no tiene un formato válido.");

        return normalizado;
    }

    private static UserResponse Map(User u) => new(
        u.Id, u.Email, $"{u.FirstName} {u.LastName}", u.Status.ToString(), u.CreatedAt, u.UpdatedAt);
}
