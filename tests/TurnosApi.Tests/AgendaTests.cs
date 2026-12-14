using TurnosApi.Domain;
using TurnosApi.Services;

namespace TurnosApi.Tests;

public class AgendaTests
{
    private static readonly DateOnly Dia = new(2030, 1, 15);
    private static DateTime A(int hora, int minuto = 0) => Dia.ToDateTime(new TimeOnly(hora, minuto));

    [Fact]
    public void SeEmpalman_DetectaTraslape()
    {
        Assert.True(Agenda.SeEmpalman(A(10), A(11), A(10, 30), A(11, 30)));
    }

    [Fact]
    public void SeEmpalman_CitasSeguidasNoChocan()
    {
        Assert.False(Agenda.SeEmpalman(A(10), A(11), A(11), A(12)));
    }

    [Theory]
    [InlineData(9, 0, 9, 30, true)]
    [InlineData(18, 30, 19, 0, true)]
    [InlineData(8, 30, 9, 30, false)]
    [InlineData(18, 45, 19, 15, false)]
    public void DentroDeHorario_RespetaAperturaYCierre(int h1, int m1, int h2, int m2, bool esperado)
    {
        var resultado = Agenda.DentroDeHorario(A(h1, m1), A(h2, m2), new TimeOnly(9, 0), new TimeOnly(19, 0));
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void HorariosDisponibles_ExcluyeBloquesOcupados()
    {
        var ocupados = new[] { (A(10), A(11)) };

        var libres = Agenda.HorariosDisponibles(Dia, new TimeOnly(9, 0), new TimeOnly(12, 0), 60, ocupados, pasoMinutos: 30);

        Assert.Equal(new[] { A(9), A(11) }, libres);
    }

    [Fact]
    public void HorariosDisponibles_NoPasaDelCierre()
    {
        var libres = Agenda.HorariosDisponibles(Dia, new TimeOnly(9, 0), new TimeOnly(10, 0), 45, Array.Empty<(DateTime, DateTime)>());

        Assert.Equal(new[] { A(9), A(9, 15) }, libres);
    }

    [Theory]
    [InlineData("Barbería El Güero", "barberia-el-guero")]
    [InlineData("  Salón  Viridiana ", "salon-viridiana")]
    [InlineData("Uñas & Más", "unas-mas")]
    public void CrearSlug_GeneraIdentificadorParaUrl(string nombre, string esperado)
    {
        Assert.Equal(esperado, Agenda.CrearSlug(nombre));
    }

    [Fact]
    public void PasswordHasher_VerificaSoloLaContrasenaCorrecta()
    {
        var hash = PasswordHasher.Hash("secreta123");

        Assert.True(PasswordHasher.Verify("secreta123", hash));
        Assert.False(PasswordHasher.Verify("otra-clave", hash));
    }
}
