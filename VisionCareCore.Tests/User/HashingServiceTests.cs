using VisionCareCore.User.Infrastructure.Hashing.BCrypt.Services;

namespace VisionCareCore.Tests.User;

public class HashingServiceTests
{
    private readonly HashingService _servicio = new();

    [Fact]
    public void Verificar_ComparaConElHashGuardado()
    {
        var hash = _servicio.HashPassword("Clave123!");

        Assert.True(_servicio.VerifyPassword("Clave123!", hash));
        Assert.False(_servicio.VerifyPassword("OtraClave1!", hash));
    }

    [Fact]
    public void Verificar_SinHashPorqueElUsuarioNoExiste_SiempreEsFalso()
    {
        Assert.False(_servicio.VerifyPassword("Clave123!", null));
    }
}
