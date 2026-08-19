using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;
using UserService.Api.Middleware;
using UserService.Infrastructure.Extensions;
using UserService.Infrastructure.Persistence;

var constructorApp = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("service", "user-service")
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();

constructorApp.Host.UseSerilog();

constructorApp.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.Authority = constructorApp.Configuration["Jwt:Authority"];
        opciones.RequireHttpsMetadata = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = constructorApp.Configuration["Jwt:Issuer"],
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

constructorApp.Services.AddAuthorization();

constructorApp.Services.AddControllers()
    .AddJsonOptions(opcionesJson => opcionesJson.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

constructorApp.Services.AddEndpointsApiExplorer();
constructorApp.Services.AddSwaggerGen(opciones =>
{
    opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegá el token JWT "
    });
    opciones.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});
constructorApp.Services.AddHealthChecks();

constructorApp.Services.AddInfrastructure(constructorApp.Configuration);

constructorApp.Services.AddCors(opciones =>
    opciones.AddDefaultPolicy(politica => politica.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var aplicacion = constructorApp.Build();

using (var ambito = aplicacion.Services.CreateScope())
{
    var bd = ambito.ServiceProvider.GetRequiredService<UserDbContext>();
    var intentos = 5;
    while (intentos > 0)
    {
        try { bd.Database.Migrate(); break; }
        catch (Exception error)
        {
            intentos--;
            Log.Warning(error, "Base de datos no lista, reintentando. Quedan {Retries}", intentos);
            if (intentos == 0) throw;
            Thread.Sleep(3000);
        }
    }
}

aplicacion.UseMiddleware<ExceptionHandlingMiddleware>();
aplicacion.UseSerilogRequestLogging();

if (aplicacion.Environment.IsDevelopment())
{
    aplicacion.UseSwagger();
    aplicacion.UseSwaggerUI();
}

aplicacion.UseCors();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.MapControllers();
aplicacion.MapHealthChecks("/health");

aplicacion.Run();

public partial class Program { }
