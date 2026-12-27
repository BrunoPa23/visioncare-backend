using VisionCareCore.HealthCare.Interfaces.Transform;

namespace VisionCareCore.Tests.HealthCare;

public class ExpirationDateParserTests
{
    [Theory]
    [InlineData("2027-05-10", "2027-05-10")]
    [InlineData("10/05/2027", "2027-05-10")]
    [InlineData("1-5-2027", "2027-05-01")]
    [InlineData(" 10.05.2027 ", "2027-05-10")]
    [InlineData("10/05/27", "2027-05-10")]
    public void Parse_ConDia_DevuelveEsaFecha(string texto, string esperada)
    {
        Assert.Equal(DateOnly.Parse(esperada), ExpirationDateParser.Parse(texto));
    }

    [Theory]
    [InlineData("12/2027", "2027-12-31")]
    [InlineData("02/28", "2028-02-29")]
    [InlineData("2027-06", "2027-06-30")]
    [InlineData("4-2027", "2027-04-30")]
    public void Parse_SoloConMes_VenceElUltimoDia(string texto, string esperada)
    {
        Assert.Equal(DateOnly.Parse(esperada), ExpirationDateParser.Parse(texto));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("No encontrada")]
    [InlineData("31/02/2027")]
    [InlineData("13/2027")]
    public void Parse_SinUnaFechaReal_DevuelveNull(string? texto)
    {
        Assert.Null(ExpirationDateParser.Parse(texto));
    }
}
