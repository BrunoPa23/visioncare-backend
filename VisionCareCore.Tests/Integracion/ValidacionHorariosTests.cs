using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VisionCareCore.Tests.Integracion;

public class ValidacionHorariosTests(VisionCareApiFactory factory) : IClassFixture<VisionCareApiFactory>
{
    private static async Task<Guid> CrearMedicamentoAsync(HttpClient cliente)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/medicine", new { nombre = "Paracetamol" });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    // Los tres tipos de recordatorio, con el mismo cuerpo que envia la app
    [Theory]
    [InlineData("Miercoles", 0, null, "08:30:00", null)]
    [InlineData("Sabado", 1, 2, null, null)]
    [InlineData("Domingo", 2, null, null, 3)]
    public async Task Crear_ConLosDatosDeSuTipo_GuardaElHorario(string day, int typeRemember, int? foods, string? specificTime, int? interval)
    {
        var (cliente, _) = await ClienteAutenticado.CrearAsync(factory);
        var medicineId = await CrearMedicamentoAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync("/api/medicine-time",
            new { medicineId, day, typeRemember, foods, specificTime, interval });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Theory]
    [InlineData(null, 1, 1, null, null, "Day")]
    [InlineData("Miércoles", 1, 1, null, null, "Day")]
    [InlineData("Monday", 1, 1, null, null, "Day")]
    [InlineData("Lunes", 7, 1, null, null, "TypeRemember")]
    [InlineData("Lunes", 1, 9, null, null, "Foods")]
    [InlineData("Lunes", 2, null, null, 9, "Interval")]
    [InlineData("Lunes", 0, 1, null, 1, "SpecificTime")]
    [InlineData("Lunes", 1, null, "08:00:00", 1, "Foods")]
    [InlineData("Lunes", 2, 1, "08:00:00", null, "Interval")]
    public async Task Crear_ConDatosInvalidos_Responde400EnEseCampo(
        string? day, int typeRemember, int? foods, string? specificTime, int? interval, string campo)
    {
        var (cliente, _) = await ClienteAutenticado.CrearAsync(factory);
        var medicineId = await CrearMedicamentoAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync("/api/medicine-time",
            new { medicineId, day, typeRemember, foods, specificTime, interval });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(campo, problema.GetProperty("errors").EnumerateObject().Single().Name);
    }

    [Fact]
    public async Task ReemplazarTodos_ConUnHorarioInvalido_Responde400YConservaLosAnteriores()
    {
        var (cliente, _) = await ClienteAutenticado.CrearAsync(factory);
        var medicineId = await CrearMedicamentoAsync(cliente);
        (await cliente.PostAsJsonAsync("/api/medicine-time", new { medicineId, day = "Lunes", typeRemember = 1, foods = 0 })).EnsureSuccessStatusCode();

        var respuesta = await cliente.PostAsJsonAsync("/api/medicine-time/update-all", new
        {
            medicineId,
            medicineTimes = new object[] { new { day = "Martes", typeRemember = 1, foods = 0 }, new { day = "Ayer", typeRemember = 1, foods = 0 } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var horarios = await cliente.GetFromJsonAsync<JsonElement>($"/api/medicine-time/by-medicine/{medicineId}");
        Assert.Equal("Lunes", horarios.EnumerateArray().Single().GetProperty("day").GetString());
    }
}
