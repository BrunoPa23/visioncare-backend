using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace VisionCareCore.Tests.Integracion;

/// <summary>
/// Usuario registrado que inicia sesion y maneja a mano las cookies, igual que la app movil.
/// Cada llamada a IniciarSesionAsync equivale a un dispositivo distinto.
/// </summary>
public class SesionDePrueba
{
    private const string Ruta = "/vc/v1/authentication";
    private const string Password = "Clave123!";
    private readonly HttpClient _cliente;

    public string Email { get; } = $"{Guid.NewGuid():N}@test.com";

    private SesionDePrueba(WebApplicationFactory<Program> factory)
    {
        _cliente = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
    }

    public static async Task<SesionDePrueba> RegistrarAsync(WebApplicationFactory<Program> factory)
    {
        var sesion = new SesionDePrueba(factory);
        var registro = await sesion._cliente.PostAsJsonAsync($"{Ruta}/sign-up", new
        {
            email = sesion.Email, password = Password, name = "Usuario", lastName = "Prueba",
            birthday = "1960-05-01", visualImpairment = "Leve"
        });
        registro.EnsureSuccessStatusCode();
        return sesion;
    }

    public Task<HttpResponseMessage> SignInAsync() =>
        _cliente.PostAsJsonAsync($"{Ruta}/sign-in", new { email = Email, password = Password });

    /// <summary>Inicia sesion y devuelve el refresh token de ese dispositivo.</summary>
    public async Task<string> IniciarSesionAsync()
    {
        var respuesta = await SignInAsync();
        respuesta.EnsureSuccessStatusCode();
        return LeerCookie(respuesta, "RefreshToken");
    }

    public Task<HttpResponseMessage> RefrescarAsync(string refreshToken) => PostConCookieAsync("refresh-token", refreshToken);

    public Task<HttpResponseMessage> CerrarSesionAsync(string refreshToken) => PostConCookieAsync("sign-out", refreshToken);

    private Task<HttpResponseMessage> PostConCookieAsync(string accion, string refreshToken)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, $"{Ruta}/{accion}");
        peticion.Headers.Add("Cookie", $"RefreshToken={refreshToken}");
        return _cliente.SendAsync(peticion);
    }

    public static string LeerCookie(HttpResponseMessage respuesta, string nombre)
    {
        var cookie = respuesta.Headers.GetValues("Set-Cookie").First(c => c.StartsWith($"{nombre}="));
        return cookie.Split(';')[0][(nombre.Length + 1)..];
    }
}
