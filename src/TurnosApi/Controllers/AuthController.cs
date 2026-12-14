using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosApi.Data;
using TurnosApi.Domain;
using TurnosApi.Dtos;
using TurnosApi.Infrastructure;
using TurnosApi.Services;

namespace TurnosApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;

    public AuthController(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    /// <summary>Registra un usuario administrador junto con su negocio.</summary>
    [HttpPost("registro")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registro(RegistroRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Ya existe una cuenta con ese correo.");

        var slugBase = Agenda.CrearSlug(request.NombreNegocio);
        var slug = slugBase;
        var intento = 1;
        while (await _db.Negocios.AnyAsync(n => n.Slug == slug, ct))
        {
            slug = $"{slugBase}-{++intento}";
        }

        var negocio = new Negocio { Nombre = request.NombreNegocio.Trim(), Slug = slug };
        var usuario = new Usuario
        {
            Nombre = request.Nombre.Trim(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            Negocio = negocio
        };

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync(ct);

        var (token, expira) = _tokens.Crear(usuario);
        return StatusCode(StatusCodes.Status201Created, new AuthResponse(token, expira, negocio.Id, negocio.Slug));
    }

    /// <summary>Inicia sesión y devuelve un token JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.Include(u => u.Negocio).FirstOrDefaultAsync(u => u.Email == email, ct);

        if (usuario is null || !PasswordHasher.Verify(request.Password, usuario.PasswordHash))
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Credenciales inválidas" });

        var (token, expira) = _tokens.Crear(usuario);
        return Ok(new AuthResponse(token, expira, usuario.NegocioId, usuario.Negocio!.Slug));
    }
}
