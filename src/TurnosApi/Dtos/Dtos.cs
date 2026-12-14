using System.ComponentModel.DataAnnotations;

namespace TurnosApi.Dtos;

public record RegistroRequest(
    [Required, StringLength(120)] string Nombre,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required, StringLength(120)] string NombreNegocio);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(string Token, DateTime ExpiraEn, int NegocioId, string SlugNegocio);

public record ServicioRequest(
    [Required, StringLength(120)] string Nombre,
    [Range(5, 480)] int DuracionMinutos,
    [Range(0, 100000)] decimal Precio);

public record ServicioResponse(int Id, string Nombre, int DuracionMinutos, decimal Precio, bool Activo);

public record CrearCitaRequest(
    [Required] int ServicioId,
    [Required, StringLength(120)] string ClienteNombre,
    [Required, Phone, StringLength(20)] string ClienteTelefono,
    [Required] DateTime Inicio);

public record CitaResponse(
    int Id,
    int ServicioId,
    string Servicio,
    string ClienteNombre,
    string ClienteTelefono,
    DateTime Inicio,
    DateTime Fin,
    string Estado);

public record ResumenDiaResponse(DateOnly Fecha, int TotalCitas, int Canceladas, decimal IngresoEstimado);
