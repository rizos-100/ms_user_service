namespace UserService.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public class UserNotFoundException : Exception
{
    public UserNotFoundException(Guid id)
        : base($"No existe un usuario con el identificador {id}.") { }
}

public class DuplicateEmailException : Exception
{
    public DuplicateEmailException(string email)
        : base($"Ya existe un usuario registrado con el email {email}.") { }
}
