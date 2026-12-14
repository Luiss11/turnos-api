using Microsoft.EntityFrameworkCore;
using TurnosApi.Data;
using TurnosApi.Domain;
using TurnosApi.Dtos;
using TurnosApi.Infrastructure;

namespace TurnosApi.Services;

public interface ICitaService
{
    Task<CitaResponse> CrearAsync(string slugNegocio, CrearCitaRequest request, CancellationToken ct);
    Task<IReadOnlyList<DateTime>> DisponibilidadAsync(string slugNegocio, int servicioId, DateOnly fecha, CancellationToken ct);
    Task<IReadOnlyList<CitaResponse>> ListarDelDiaAsync(int negocioId, DateOnly fecha, CancellationToken ct);
    Task CancelarAsync(int negocioId, int citaId, CancellationToken ct);
    Task<ResumenDiaResponse> ResumenAsync(int negocioId, DateOnly fecha, CancellationToken ct);
}

public class CitaService : ICitaService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public CitaService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<CitaResponse> CrearAsync(string slugNegocio, CrearCitaRequest request, CancellationToken ct)
    {
        var negocio = await BuscarNegocioAsync(slugNegocio, ct);
        var servicio = await _db.Servicios
            .FirstOrDefaultAsync(s => s.Id == request.ServicioId && s.NegocioId == negocio.Id && s.Activo, ct)
            ?? throw new NotFoundException("El servicio no existe o no está activo.");

        var inicio = request.Inicio;
        var fin = inicio.AddMinutes(servicio.DuracionMinutos);

        if (inicio <= _clock.GetLocalNow().DateTime)
            throw new BusinessRuleException("No se pueden agendar citas en el pasado.");

        if (!Agenda.DentroDeHorario(inicio, fin, negocio.HoraApertura, negocio.HoraCierre))
            throw new BusinessRuleException("La cita está fuera del horario del negocio.");

        var hayEmpalme = await _db.Citas.AnyAsync(c =>
            c.NegocioId == negocio.Id &&
            c.Estado != EstadoCita.Cancelada &&
            c.Inicio < fin && inicio < c.Fin, ct);

        if (hayEmpalme)
            throw new ConflictException("Ese horario ya está ocupado.");

        var cita = new Cita
        {
            NegocioId = negocio.Id,
            ServicioId = servicio.Id,
            ClienteNombre = request.ClienteNombre.Trim(),
            ClienteTelefono = request.ClienteTelefono.Trim(),
            Inicio = inicio,
            Fin = fin
        };

        _db.Citas.Add(cita);
        await _db.SaveChangesAsync(ct);
        cita.Servicio = servicio;
        return ToResponse(cita);
    }

    public async Task<IReadOnlyList<DateTime>> DisponibilidadAsync(string slugNegocio, int servicioId, DateOnly fecha, CancellationToken ct)
    {
        var negocio = await BuscarNegocioAsync(slugNegocio, ct);
        var servicio = await _db.Servicios
            .FirstOrDefaultAsync(s => s.Id == servicioId && s.NegocioId == negocio.Id && s.Activo, ct)
            ?? throw new NotFoundException("El servicio no existe o no está activo.");

        var (desde, hasta) = RangoDelDia(fecha);
        var ocupados = await _db.Citas
            .Where(c => c.NegocioId == negocio.Id && c.Estado != EstadoCita.Cancelada && c.Inicio >= desde && c.Inicio < hasta)
            .Select(c => new { c.Inicio, c.Fin })
            .ToListAsync(ct);

        var ahora = _clock.GetLocalNow().DateTime;
        return Agenda.HorariosDisponibles(
                fecha, negocio.HoraApertura, negocio.HoraCierre, servicio.DuracionMinutos,
                ocupados.Select(o => (o.Inicio, o.Fin)))
            .Where(h => h > ahora)
            .ToList();
    }

    public async Task<IReadOnlyList<CitaResponse>> ListarDelDiaAsync(int negocioId, DateOnly fecha, CancellationToken ct)
    {
        var (desde, hasta) = RangoDelDia(fecha);
        var citas = await _db.Citas
            .Include(c => c.Servicio)
            .Where(c => c.NegocioId == negocioId && c.Inicio >= desde && c.Inicio < hasta)
            .OrderBy(c => c.Inicio)
            .ToListAsync(ct);

        return citas.Select(ToResponse).ToList();
    }

    public async Task CancelarAsync(int negocioId, int citaId, CancellationToken ct)
    {
        var cita = await _db.Citas.FirstOrDefaultAsync(c => c.Id == citaId && c.NegocioId == negocioId, ct)
            ?? throw new NotFoundException("La cita no existe.");

        if (cita.Estado == EstadoCita.Cancelada) return;

        cita.Estado = EstadoCita.Cancelada;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ResumenDiaResponse> ResumenAsync(int negocioId, DateOnly fecha, CancellationToken ct)
    {
        var (desde, hasta) = RangoDelDia(fecha);
        var citas = await _db.Citas
            .Include(c => c.Servicio)
            .Where(c => c.NegocioId == negocioId && c.Inicio >= desde && c.Inicio < hasta)
            .ToListAsync(ct);

        var activas = citas.Where(c => c.Estado != EstadoCita.Cancelada).ToList();
        var ingreso = activas.Sum(c => c.Servicio?.Precio ?? 0m);
        return new ResumenDiaResponse(fecha, activas.Count, citas.Count - activas.Count, ingreso);
    }

    private async Task<Negocio> BuscarNegocioAsync(string slug, CancellationToken ct)
        => await _db.Negocios.FirstOrDefaultAsync(n => n.Slug == slug, ct)
           ?? throw new NotFoundException("El negocio no existe.");

    private static (DateTime Desde, DateTime Hasta) RangoDelDia(DateOnly fecha)
    {
        var desde = fecha.ToDateTime(TimeOnly.MinValue);
        return (desde, desde.AddDays(1));
    }

    private static CitaResponse ToResponse(Cita c) => new(
        c.Id, c.ServicioId, c.Servicio?.Nombre ?? string.Empty,
        c.ClienteNombre, c.ClienteTelefono, c.Inicio, c.Fin, c.Estado.ToString());
}
