using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VisionCareCore.HealthCare.Application.Internal.CommandServices;
using VisionCareCore.HealthCare.Domain.Model.Aggregates;
using VisionCareCore.HealthCare.Domain.Model.Commands;
using VisionCareCore.HealthCare.Domain.Model.ValueObjects;
using VisionCareCore.HealthCare.Infrastructure.Persistence.EFC.Repositories;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Configuration;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;

namespace VisionCareCore.Tests.HealthCare;

/// <summary>
/// Atomicidad del reemplazo de horarios con repositorios reales sobre SQLite en memoria.
/// </summary>
public sealed class ReemplazoDeHorariosTests : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly Guid _medicineId;

    public ReemplazoDeHorariosTests()
    {
        _conexion.Open();
        using var context = NuevoContexto();
        context.Database.EnsureCreated();

        var usuario = new AuthUser("horarios@test.com", "hash", "Ana", "Prueba", new DateTime(1960, 5, 1), DateTime.UtcNow, VisualImpairmentLevel.Leve);
        context.AuthUsers.Add(usuario);
        context.SaveChanges();
        var medicamento = new Medicine("Paracetamol", "", "", "", usuario.Id, null, null);
        context.Medicines.Add(medicamento);
        context.SaveChanges();
        _medicineId = medicamento.Id;
    }

    // Un contexto por operacion, como en cada peticion de la API
    private AppDbContext NuevoContexto() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

    private async Task ReemplazarAsync(params string?[] dias)
    {
        await using var context = NuevoContexto();
        var servicio = new MedicineTimeCommandService(new MedicineTimeRepository(context), new UnitOfWork(context));
        await servicio.Handle(new ReplaceMedicineTimesCommand(_medicineId,
            dias.Select(dia => new CreateMedicineTimeCommand(_medicineId, dia!, Type_Remember.foods, Foods.Lunch, null, null)).ToList()));
    }

    private async Task<List<string>> DiasGuardadosAsync()
    {
        await using var context = NuevoContexto();
        return await context.MedicineTimes.Select(t => t.Day).OrderBy(d => d).ToListAsync();
    }

    [Fact]
    public async Task Reemplazar_DejaSoloLosHorariosNuevos()
    {
        await ReemplazarAsync("Lunes", "Martes");

        await ReemplazarAsync("Viernes");

        Assert.Equal(["Viernes"], await DiasGuardadosAsync());
    }

    [Fact]
    public async Task Reemplazar_SiUnHorarioNoSePuedeGuardar_ConservaLosAnteriores()
    {
        await ReemplazarAsync("Lunes", "Martes");

        // La base rechaza el segundo horario porque el dia es obligatorio
        await Assert.ThrowsAsync<DbUpdateException>(() => ReemplazarAsync("Viernes", null));

        Assert.Equal(["Lunes", "Martes"], await DiasGuardadosAsync());
    }

    public void Dispose() => _conexion.Dispose();
}
