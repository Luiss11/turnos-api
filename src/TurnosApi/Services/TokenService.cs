using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TurnosApi.Domain;

namespace TurnosApi.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = "TurnosApi";
    public string Audience { get; set; } = "TurnosApi";
    public string Key { get; set; } = string.Empty;
    public int ExpiraHoras { get; set; } = 8;
}

public interface ITokenService
{
    (string Token, DateTime ExpiraEn) Crear(Usuario usuario);
}

/// <summary>Genera tokens JWT con el id del usuario y de su negocio.</summary>
public class TokenService : ITokenService
{
    public const string NegocioClaim = "negocio_id";
    private readonly JwtOptions _options;

    public TokenService(JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Key) || options.Key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres.");
        }
        _options = options;
    }

    public (string Token, DateTime ExpiraEn) Crear(Usuario usuario)
    {
        var expira = DateTime.UtcNow.AddHours(_options.ExpiraHoras);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
            new Claim(NegocioClaim, usuario.NegocioId.ToString())
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expira,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
