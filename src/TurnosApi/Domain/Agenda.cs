namespace TurnosApi.Domain;

/// <summary>
/// Reglas de agenda sin dependencias externas: horario del negocio,
/// empalmes entre citas y cálculo de horarios disponibles.
/// </summary>
public static class Agenda
{
    /// <summary>Indica si dos intervalos [inicioA, finA) y [inicioB, finB) se empalman.</summary>
    public static bool SeEmpalman(DateTime inicioA, DateTime finA, DateTime inicioB, DateTime finB)
        => inicioA < finB && inicioB < finA;

    /// <summary>Indica si la cita completa cae dentro del horario del negocio.</summary>
    public static bool DentroDeHorario(DateTime inicio, DateTime fin, TimeOnly apertura, TimeOnly cierre)
    {
        if (inicio.Date != fin.Date && fin.TimeOfDay != TimeSpan.Zero)
        {
            return false;
        }

        var horaInicio = TimeOnly.FromDateTime(inicio);
        var horaFin = TimeOnly.FromDateTime(fin);
        return horaInicio >= apertura && horaFin <= cierre && fin > inicio;
    }

    /// <summary>
    /// Calcula los horarios libres de un día para un servicio de cierta duración,
    /// en saltos fijos (por defecto cada 15 minutos).
    /// </summary>
    public static IReadOnlyList<DateTime> HorariosDisponibles(
        DateOnly fecha,
        TimeOnly apertura,
        TimeOnly cierre,
        int duracionMinutos,
        IEnumerable<(DateTime Inicio, DateTime Fin)> ocupados,
        int pasoMinutos = 15)
    {
        if (duracionMinutos <= 0) throw new ArgumentOutOfRangeException(nameof(duracionMinutos));
        if (pasoMinutos <= 0) throw new ArgumentOutOfRangeException(nameof(pasoMinutos));

        var bloques = ocupados.ToList();
        var libres = new List<DateTime>();
        var cursor = fecha.ToDateTime(apertura);
        var limite = fecha.ToDateTime(cierre);
        var duracion = TimeSpan.FromMinutes(duracionMinutos);

        while (cursor + duracion <= limite)
        {
            var fin = cursor + duracion;
            if (!bloques.Any(b => SeEmpalman(cursor, fin, b.Inicio, b.Fin)))
            {
                libres.Add(cursor);
            }
            cursor = cursor.AddMinutes(pasoMinutos);
        }

        return libres;
    }

    /// <summary>Convierte un nombre de negocio en un identificador para URL.</summary>
    public static string CrearSlug(string nombre)
    {
        var normalizado = nombre.Trim().ToLowerInvariant()
            .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i')
            .Replace('ó', 'o').Replace('ú', 'u').Replace('ü', 'u').Replace('ñ', 'n');

        var chars = normalizado.Select(c => (c is >= 'a' and <= 'z') || char.IsDigit(c) ? c : '-').ToArray();
        var slug = new string(chars);
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }
}
