using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosApi.Data;
using TurnosApi.Domain;
using TurnosApi.Dtos;
using TurnosApi.Infrastructure;

namespace TurnosApi.Controllers;

/// <summary>Catálogo de servicios del negocio del usuario autenticado.</summary>
[ApiController]
[Authorize]
[Route("api/servicios")]
public class ServiciosController : ControllerBase
{
    private readonly AppDbContext _db;

    public ServiciosController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IReadOnlyList<ServicioResponse>> Listar(CancellationToken ct)
    {
        var negocioId = User.NegocioId();
        return await _db.Servicios
            .Where(s => s.NegocioId == negocioId)
            .OrderBy(s => s.Nombre)
            .Select(s => new ServicioResponse(s.Id, s.Nombre, s.DuracionMinutos, s.Precio, s.Activo))
            .ToListAsync(ct);
    }

    [HttpPost]
    [ProducesResponseType<ServicioResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(ServicioRequest request, CancellationToken ct)
    {
        var servicio = new Servicio
        {
            NegocioId = User.NegocioId(),
            Nombre = request.Nombre.Trim(),
            DuracionMinutos = request.DuracionMinutos,
            Precio = request.Precio
        };

        _db.Servicios.Add(servicio);
        await _db.SaveChangesAsync(ct);

        var response = new ServicioResponse(servicio.Id, servicio.Nombre, servicio.DuracionMinutos, servicio.Precio, servicio.Activo);
        return CreatedAtAction(nameof(Listar), null, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ServicioResponse> Actualizar(int id, ServicioRequest request, CancellationToken ct)
    {
        var servicio = await Buscar(id, ct);
        servicio.Nombre = request.Nombre.Trim();
        servicio.DuracionMinutos = request.DuracionMinutos;
        servicio.Precio = request.Precio;
        await _db.SaveChangesAsync(ct);
        return new ServicioResponse(servicio.Id, servicio.Nombre, servicio.DuracionMinutos, servicio.Precio, servicio.Activo);
    }

    /// <summary>Desactiva el servicio (no se borra para conservar el historial de citas).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var servicio = await Buscar(id, ct);
        servicio.Activo = false;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<Servicio> Buscar(int id, CancellationToken ct)
    {
        var negocioId = User.NegocioId();
        return await _db.Servicios.FirstOrDefaultAsync(s => s.Id == id && s.NegocioId == negocioId, ct)
               ?? throw new NotFoundException("El servicio no existe.");
    }
}
