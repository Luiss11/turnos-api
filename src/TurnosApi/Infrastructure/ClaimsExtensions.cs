using System.Security.Claims;
using TurnosApi.Services;

namespace TurnosApi.Infrastructure;

public static class ClaimsExtensions
{
    /// <summary>Obtiene el negocio del usuario autenticado desde el token JWT.</summary>
    public static int NegocioId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirstValue(TokenService.NegocioClaim);
        return int.TryParse(valor, out var id)
            ? id
            : throw new UnauthorizedAccessException("El token no contiene un negocio válido.");
    }
}
