# Turnos API

API REST en **C# / ASP.NET Core 8** para que negocios de servicios (barberías, salones de belleza, consultorios) administren su agenda y sus clientes reserven citas en línea.

Es la versión en .NET del backend de citas que uso en [Cítame](https://citix.lat), mi plataforma SaaS en producción.

## Tecnologías

- **C# 12 / .NET 8**, ASP.NET Core Web API con controladores
- **Entity Framework Core 8**: SQLite por defecto y SQL Server configurable
- **Autenticación JWT** y contraseñas con hash PBKDF2
- **Swagger / OpenAPI** para documentar y probar los endpoints
- **xUnit**: pruebas unitarias y de integración con `WebApplicationFactory`
- **GitHub Actions** (compila y corre las pruebas en cada push) y **Docker**

## Funcionalidades

- Registro e inicio de sesión del dueño del negocio (multi-negocio: cada uno ve solo sus datos).
- CRUD de servicios con duración y precio.
- Página pública por negocio: servicios, horarios disponibles y reservación.
- Reglas de agenda: horario del negocio, no se permiten citas empalmadas ni en el pasado.
- Agenda del día, cancelación de citas y resumen diario con ingreso estimado.
- Errores con formato estándar `ProblemDetails` (404, 409, 422).

## Arquitectura

```
src/TurnosApi
├── Controllers/     Endpoints REST (auth, servicios, citas, público)
├── Domain/          Entidades y reglas de agenda sin dependencias (Agenda.cs)
├── Data/            DbContext de Entity Framework Core
├── Services/        Lógica de negocio (citas, tokens JWT, hash de contraseñas)
├── Dtos/            Contratos de entrada y salida con validaciones
└── Infrastructure/  Manejo global de errores y extensiones
tests/TurnosApi.Tests
├── AgendaTests.cs   Pruebas unitarias de las reglas de agenda
└── ApiTests.cs      Pruebas de integración de la API completa
```

## Cómo correrlo

```bash
dotnet run --project src/TurnosApi
# Abre http://localhost:5080/swagger
```

Pruebas:

```bash
dotnet test
```

Con Docker:

```bash
docker build -t turnos-api .
docker run -p 8080:8080 turnos-api
```

Para usar SQL Server, cambia en `appsettings.json`:

```json
"Database": { "Provider": "SqlServer" },
"ConnectionStrings": { "Default": "Server=localhost;Database=Turnos;User Id=sa;Password=...;TrustServerCertificate=True" }
```

## Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/registro` | Crea el usuario y su negocio |
| POST | `/api/auth/login` | Devuelve un token JWT |
| GET/POST | `/api/servicios` | Lista o crea servicios (requiere token) |
| PUT/DELETE | `/api/servicios/{id}` | Edita o desactiva un servicio |
| GET | `/api/citas?fecha=2027-01-15` | Agenda del día |
| GET | `/api/citas/resumen?fecha=2027-01-15` | Resumen del día |
| POST | `/api/citas/{id}/cancelar` | Cancela una cita |
| GET | `/api/negocios/{slug}/servicios` | Servicios públicos del negocio |
| GET | `/api/negocios/{slug}/disponibilidad?servicioId=1&fecha=2027-01-15` | Horarios libres |
| POST | `/api/negocios/{slug}/citas` | El cliente reserva una cita |

## Autor

Luis Ángel Simental Gutiérrez · Durango, México · [GitHub](https://github.com/Luiss11)
