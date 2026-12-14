using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosApi.Data;
using TurnosApi.Dtos;
using TurnosApi.Infrastructure;
using TurnosApi.Services;

namespace TurnosApi.Controllers;

/// <summary>Endpoints públicos que usan los clientes para reservar.</summary>
[ApiController]
[Route("api/negocios/{slug}")]
public class PublicoController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICitaService _citas;

    public PublicoController(AppDbContext db, ICitaService citas)
    {
        _db = db;
        _citas = citas;
    }

    /// <summary>Servicios activos de un negocio.</summary>
    [HttpGet("servicios")]
    public async Task<IReadOnlyList<ServicioResponse>> Servicios(string slug, CancellationToken ct)
    {
        var existe = await _db.Negocios.AnyAsync(n => n.Slug == slug, ct);
        if (!existe) throw new NotFoundException("El negocio no existe.");

        return await _db.Servicios
            .Where(s => s.Negocio!.Slug == slug && s.Activo)
            .OrderBy(s => s.Nombre)
            .Select(s => new ServicioResponse(s.Id, s.Nombre, s.DuracionMinutos, s.Precio, s.Activo))
            .ToListAsync(ct);
    }

    /// <summary>Horarios libres para un servicio en una fecha.</summary>
    [HttpGet("disponibilidad")]
    public Task<IReadOnlyList<DateTime>> Disponibilidad(string slug, [FromQuery] int servicioId, [FromQuery] DateOnly fecha, CancellationToken ct)
        => _citas.DisponibilidadAsync(slug, servicioId, fecha, ct);

    /// <summary>Agenda una cita como cliente.</summary>
    [HttpPost("citas")]
    [ProducesResponseType<CitaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reservar(string slug, CrearCitaRequest request, CancellationToken ct)
    {
        var cita = await _citas.CrearAsync(slug, request, ct);
        return StatusCode(StatusCodes.Status201Created, cita);
    }
}
