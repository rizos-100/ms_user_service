# UserService

Microservicio de gestión de usuarios construido en .NET 10 siguiendo una arquitectura por capas (Clean Architecture):

- **UserService.Domain** — entidades y contratos de repositorio.
- **UserService.Application** — casos de uso, DTOs y servicios de aplicación.
- **UserService.Infrastructure** — acceso a datos (EF Core + MySQL), caché (Redis) e inyección de dependencias.
- **UserService.Api** — API REST (ASP.NET Core), autenticación JWT y Swagger.

## Requisitos previos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (para MySQL y Redis)
- Un servicio externo de autenticación que emita JWT (ver [Autenticación](#autenticación)), si querés probar los endpoints protegidos.

## 1. Levantar la infraestructura (Docker)

El repo trae un `docker-compose.yml` con MySQL y Redis. La API en sí **no** corre en Docker, se ejecuta localmente con el SDK de .NET y se conecta a estos contenedores.

```bash
docker compose up -d
```

Esto levanta:

| Servicio | Imagen       | Puerto host | Credenciales / datos                                   |
|----------|--------------|-------------|----------------------------------------------------------|
| MySQL    | `mysql:8`    | `3307`      | db: `userdb`, user: `useruser`, pass: `userpass`         |
| Redis    | `redis:7-alpine` | `6380`  | sin auth                                                  |

Para verificar que ambos están saludables:

```bash
docker compose ps
```

Para detenerlos (conservando los datos):

```bash
docker compose down
```

Para detenerlos y borrar el volumen de datos de MySQL:

```bash
docker compose down -v
```

## 2. Configuración

La configuración por defecto en [UserService.Api/appsettings.json](UserService.Api/appsettings.json) ya apunta a los puertos que expone el `docker-compose.yml`, así que no hace falta tocar nada para desarrollo local:

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Port=3307;Database=userdb;User=useruser;Password=userpass",
    "Redis": "localhost:6380"
  },
  "Jwt": {
    "Issuer": "auth-service",
    "Authority": "http://localhost:5176"
  }
}
```

Si tu servicio de autenticación corre en otra URL o con otro `Issuer`, ajustá esos valores (o sobrescribilos con variables de entorno, p. ej. `Jwt__Authority`, `ConnectionStrings__Default`).

## 3. Base de datos

No hace falta correr las migraciones a mano: al iniciar, la API ejecuta `Database.Migrate()` automáticamente (con reintentos por si MySQL todavía no está listo). Si preferís aplicarlas manualmente:

```bash
dotnet tool install --global dotnet-ef   # solo la primera vez
dotnet ef database update --project UserService.Infrastructure --startup-project UserService.Api
```

## 4. Correr la API

```bash
dotnet restore
dotnet run --project UserService.Api
```

Por defecto queda disponible en:

- HTTP: `http://localhost:5073`
- HTTPS: `https://localhost:7077`
- Swagger UI: `http://localhost:5073/swagger`
- Health check: `http://localhost:5073/health`

## Autenticación

Todos los endpoints de `UsersController` requieren un JWT Bearer válido, emitido por el `auth-service` configurado en `Jwt:Authority`/`Jwt:Issuer`. La API valida el token contra ese emisor (no emite tokens propios). Para probar desde Swagger, hacé clic en **Authorize** y pegá el token con el formato `Bearer <token>`.

## Endpoints principales

| Método | Ruta                  | Descripción                          |
|--------|-----------------------|---------------------------------------|
| POST   | `/api/users`           | Crea un usuario                       |
| GET    | `/api/users/{id}`      | Obtiene un usuario por id             |
| GET    | `/api/users`            | Lista usuarios paginados (`page`, `pageSize`) |
| PUT    | `/api/users/{id}`      | Actualiza el perfil de un usuario     |
| DELETE | `/api/users/{id}`      | Desactiva (baja lógica) un usuario    |

## Resumen rápido

```bash
docker compose up -d
dotnet restore
dotnet run --project UserService.Api
# abrir http://localhost:5073/swagger
```
