using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TurnosApi.Data;
using TurnosApi.Dtos;

namespace TurnosApi.Tests;

/// <summary>Levanta la API completa con una base SQLite en memoria.</summary>
public class TurnosApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}

public class ApiTests : IClassFixture<TurnosApiFactory>
{
    private readonly TurnosApiFactory _factory;

    public ApiTests(TurnosApiFactory factory) => _factory = factory;

    private static DateTime DentroDeDosDias(int hora) => DateTime.Today.AddDays(2).AddHours(hora);

    private async Task<(HttpClient Admin, AuthResponse Auth)> RegistrarNegocioAsync()
    {
        var client = _factory.CreateClient();
        var email = $"dueno{Guid.NewGuid():N}@ejemplo.com";
        var respuesta = await client.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Luis", email, "clave-segura-1", "Barbería Centro"));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var auth = (await respuesta.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    private static async Task<ServicioResponse> CrearServicioAsync(HttpClient admin, int minutos = 30)
    {
        var respuesta = await admin.PostAsJsonAsync("/api/servicios", new ServicioRequest("Corte de cabello", minutos, 150m));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<ServicioResponse>())!;
    }

    [Fact]
    public async Task Servicios_RequierenToken()
    {
        var client = _factory.CreateClient();
        var respuesta = await client.GetAsync("/api/servicios");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_ConContrasenaIncorrecta_Devuelve401()
    {
        var client = _factory.CreateClient();
        var email = $"x{Guid.NewGuid():N}@ejemplo.com";
        await client.PostAsJsonAsync("/api/auth/registro", new RegistroRequest("Ana", email, "clave-correcta", "Salón Ana"));

        var respuesta = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Reservar_CitaValida_ApareceEnLaAgendaYEnElResumen()
    {
        var (admin, auth) = await RegistrarNegocioAsync();
        var servicio = await CrearServicioAsync(admin);
        var publico = _factory.CreateClient();
        var inicio = DentroDeDosDias(10);

        var reserva = await publico.PostAsJsonAsync($"/api/negocios/{auth.SlugNegocio}/citas",
            new CrearCitaRequest(servicio.Id, "Cliente Uno", "6181234567", inicio));
        Assert.Equal(HttpStatusCode.Created, reserva.StatusCode);

        var fecha = DateOnly.FromDateTime(inicio).ToString("yyyy-MM-dd");
        var agenda = await admin.GetFromJsonAsync<List<CitaResponse>>($"/api/citas?fecha={fecha}");
        var resumen = await admin.GetFromJsonAsync<ResumenDiaResponse>($"/api/citas/resumen?fecha={fecha}");

        Assert.Single(agenda!);
        Assert.Equal(inicio.AddMinutes(30), agenda![0].Fin);
        Assert.Equal(1, resumen!.TotalCitas);
        Assert.Equal(150m, resumen.IngresoEstimado);
    }

    [Fact]
    public async Task Reservar_HorarioOcupado_Devuelve409()
    {
        var (admin, auth) = await RegistrarNegocioAsync();
        var servicio = await CrearServicioAsync(admin, minutos: 60);
        var publico = _factory.CreateClient();
        var url = $"/api/negocios/{auth.SlugNegocio}/citas";

        await publico.PostAsJsonAsync(url, new CrearCitaRequest(servicio.Id, "Primero", "6181111111", DentroDeDosDias(12)));
        var choque = await publico.PostAsJsonAsync(url,
            new CrearCitaRequest(servicio.Id, "Segundo", "6182222222", DentroDeDosDias(12).AddMinutes(30)));

        Assert.Equal(HttpStatusCode.Conflict, choque.StatusCode);
    }

    [Fact]
    public async Task Reservar_FueraDeHorario_Devuelve422()
    {
        var (admin, auth) = await RegistrarNegocioAsync();
        var servicio = await CrearServicioAsync(admin);
        var publico = _factory.CreateClient();

        var respuesta = await publico.PostAsJsonAsync($"/api/negocios/{auth.SlugNegocio}/citas",
            new CrearCitaRequest(servicio.Id, "Madrugador", "6183333333", DentroDeDosDias(7)));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
    }

    [Fact]
    public async Task Cancelar_LiberaElHorarioEnLaDisponibilidad()
    {
        var (admin, auth) = await RegistrarNegocioAsync();
        var servicio = await CrearServicioAsync(admin, minutos: 60);
        var publico = _factory.CreateClient();
        var inicio = DentroDeDosDias(15);
        var fecha = DateOnly.FromDateTime(inicio).ToString("yyyy-MM-dd");
        var urlDisponibilidad = $"/api/negocios/{auth.SlugNegocio}/disponibilidad?servicioId={servicio.Id}&fecha={fecha}";

        var reserva = await publico.PostAsJsonAsync($"/api/negocios/{auth.SlugNegocio}/citas",
            new CrearCitaRequest(servicio.Id, "Cliente", "6184444444", inicio));
        var cita = (await reserva.Content.ReadFromJsonAsync<CitaResponse>())!;

        var antes = await publico.GetFromJsonAsync<List<DateTime>>(urlDisponibilidad);
        Assert.DoesNotContain(inicio, antes!);

        var cancelar = await admin.PostAsync($"/api/citas/{cita.Id}/cancelar", null);
        Assert.Equal(HttpStatusCode.NoContent, cancelar.StatusCode);

        var despues = await publico.GetFromJsonAsync<List<DateTime>>(urlDisponibilidad);
        Assert.Contains(inicio, despues!);
    }

    [Fact]
    public async Task Negocio_NoVeServiciosDeOtroNegocio()
    {
        var (adminA, _) = await RegistrarNegocioAsync();
        var (adminB, _) = await RegistrarNegocioAsync();
        await CrearServicioAsync(adminA);

        var serviciosB = await adminB.GetFromJsonAsync<List<ServicioResponse>>("/api/servicios");

        Assert.Empty(serviciosB!);
    }
}
