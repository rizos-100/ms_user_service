using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UserService.Infrastructure.Persistence;

public class UserDbContextFactory : IDesignTimeDbContextFactory<UserDbContext>
{
    public UserDbContext CreateDbContext(string[] args)
    {
        var cadenaConexion = Environment.GetEnvironmentVariable("USER_DB_CONNECTION")
            ?? "Server=localhost;Port=3307;Database=userdb;User=useruser;Password=userpass";

        var constructorOpciones = new DbContextOptionsBuilder<UserDbContext>();
        constructorOpciones.UseMySQL(cadenaConexion);

        return new UserDbContext(constructorOpciones.Options);
    }
}
