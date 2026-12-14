using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnosApi.Dtos;
using TurnosApi.Infrastructure;
using TurnosApi.Services;

namespace TurnosApi.Controllers;

/// <summary>Agenda del negocio para el administrador autenticado.</summary>
[ApiController]
[Authorize]
[Route("api/citas")]
public class CitasController : ControllerBase
{
    private readonly ICitaService _citas;

    public CitasController(ICitaService citas) => _citas = citas;

    /// <summary>Lista las citas de un día (formato yyyy-MM-dd).</summary>
    [HttpGet]
    public Task<IReadOnlyList<CitaResponse>> DelDia([FromQuery] DateOnly fecha, CancellationToken ct)
        => _citas.ListarDelDiaAsync(User.NegocioId(), fecha, ct);

    /// <summary>Resumen del día: citas, cancelaciones e ingreso estimado.</summary>
    [HttpGet("resumen")]
    public Task<ResumenDiaResponse> Resumen([FromQuery] DateOnly fecha, CancellationToken ct)
        => _citas.ResumenAsync(User.NegocioId(), fecha, ct);

    [HttpPost("{id:int}/cancelar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct)
    {
        await _citas.CancelarAsync(User.NegocioId(), id, ct);
        return NoContent();
    }
}
