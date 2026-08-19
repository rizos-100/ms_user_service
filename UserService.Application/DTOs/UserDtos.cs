namespace UserService.Application.DTOs;

public record CreateUserRequest(string Email, string FirstName, string LastName);
public record UpdateUserRequest(string FirstName, string LastName);

public record UserResponse(
    Guid Id,
    string Email,
    string FullName,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
