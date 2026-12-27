using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VisionCareCore.HealthCare.Domain.Model.Aggregates;
using VisionCareCore.HealthCare.Infrastructure.Persistence.EFC.Repositories;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Configuration;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;

namespace VisionCareCore.Tests.Shared;

/// <summary>
/// Prueba los metodos de BaseRepository con claves Guid sobre SQLite en memoria,
/// usando MedicineRepository como repositorio concreto.
/// </summary>
public sealed class BaseRepositoryTests : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly AppDbContext _context;
    private readonly MedicineRepository _repositorio;
    private readonly AuthUser _usuario = new("repositorio@test.com", "hash", "Ana", "Prueba", new DateTime(1960, 5, 1), DateTime.UtcNow, VisualImpairmentLevel.Leve);

    public BaseRepositoryTests()
    {
        _conexion.Open();
        _context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);
        _context.Database.EnsureCreated();
        // Cada medicamento pertenece a un usuario existente
        _context.AuthUsers.Add(_usuario);
        _context.SaveChanges();
        _repositorio = new MedicineRepository(_context);
    }

    private Medicine NuevoMedicamento(string nombre) => NuevoMedicamento(nombre, _usuario.Id);

    private static Medicine NuevoMedicamento(string nombre, Guid userId) =>
        new(nombre, "descripcion", "efectos", "advertencias", userId, null, null);

    [Fact]
    public async Task FindByIdAsync_ConGuidExistente_DevuelveLaEntidad()
    {
        var medicamento = NuevoMedicamento("Paracetamol");
        await _repositorio.AddAsync(medicamento);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var encontrado = await _repositorio.FindByIdAsync(medicamento.Id);

        Assert.NotNull(encontrado);
        Assert.Equal("Paracetamol", encontrado.Nombre);
    }

    [Fact]
    public async Task FindByIdAsync_ConGuidInexistente_DevuelveNull()
    {
        Assert.Null(await _repositorio.FindByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AddAsync_NoGuardaHastaQueSeCompletaLaUnidadDeTrabajo()
    {
        await _repositorio.AddAsync(NuevoMedicamento("Paracetamol"));
        Assert.Empty(await _repositorio.ListAsync());

        await new UnitOfWork(_context).CompleteAsync();
        Assert.Single(await _repositorio.ListAsync());
    }

    [Fact]
    public async Task AddAsync_ConUnUsuarioInexistente_NoSeGuarda()
    {
        await _repositorio.AddAsync(NuevoMedicamento("Paracetamol", Guid.NewGuid()));

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task Remove_EliminaSoloEsaEntidad()
    {
        var aBorrar = NuevoMedicamento("Ibuprofeno");
        var aConservar = NuevoMedicamento("Amoxicilina");
        await _repositorio.AddAsync(aBorrar);
        await _repositorio.AddAsync(aConservar);
        await _context.SaveChangesAsync();

        _repositorio.Remove(aBorrar);
        await _context.SaveChangesAsync();

        var restantes = await _repositorio.ListAsync();
        Assert.Equal(aConservar.Id, Assert.Single(restantes).Id);
    }

    public void Dispose()
    {
        _context.Dispose();
        _conexion.Dispose();
    }
}
