namespace TurnosApi.Domain;

/// <summary>Usuario administrador de un negocio (dueño o encargado).</summary>
public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int NegocioId { get; set; }
    public Negocio? Negocio { get; set; }
}

/// <summary>Negocio de servicios (barbería, salón, consultorio...).</summary>
public class Negocio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public TimeOnly HoraApertura { get; set; } = new(9, 0);
    public TimeOnly HoraCierre { get; set; } = new(19, 0);
    public List<Servicio> Servicios { get; set; } = new();
    public List<Cita> Citas { get; set; } = new();
}

/// <summary>Servicio que ofrece un negocio, con duración y precio.</summary>
public class Servicio
{
    public int Id { get; set; }
    public int NegocioId { get; set; }
    public Negocio? Negocio { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int DuracionMinutos { get; set; }
    public decimal Precio { get; set; }
    public bool Activo { get; set; } = true;
}

public enum EstadoCita
{
    Confirmada = 0,
    Cancelada = 1,
    Completada = 2
}

/// <summary>Cita agendada por un cliente para un servicio.</summary>
public class Cita
{
    public int Id { get; set; }
    public int NegocioId { get; set; }
    public Negocio? Negocio { get; set; }
    public int ServicioId { get; set; }
    public Servicio? Servicio { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteTelefono { get; set; } = string.Empty;
    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public EstadoCita Estado { get; set; } = EstadoCita.Confirmada;
    public DateTime CreadaEn { get; set; } = DateTime.UtcNow;
}
