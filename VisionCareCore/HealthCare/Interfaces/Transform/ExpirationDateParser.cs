using System.Globalization;

namespace VisionCareCore.HealthCare.Interfaces.Transform;

/// <summary>
/// Convierte a fecha el vencimiento que lee el OCR de la caja. Cuando solo hay mes y ano
/// (lo habitual en medicamentos) vence el ultimo dia de ese mes.
/// </summary>
public static class ExpirationDateParser
{
    private static readonly string[] ConDia = ["yyyy-MM-dd", "d/M/yyyy", "d-M-yyyy", "d.M.yyyy", "d/M/yy", "d-M-yy"];
    private static readonly string[] SoloMes = ["yyyy-MM", "M/yyyy", "M-yyyy", "M.yyyy", "M/yy", "M-yy"];

    /// <summary>Devuelve null si no hay fecha o el texto no es una fecha, por ejemplo "No encontrada".</summary>
    public static DateOnly? Parse(string? texto)
    {
        texto = texto?.Trim();
        if (string.IsNullOrEmpty(texto)) return null;

        if (DateOnly.TryParseExact(texto, ConDia, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            return fecha;

        if (DateOnly.TryParseExact(texto, SoloMes, CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes))
            return new DateOnly(mes.Year, mes.Month, DateTime.DaysInMonth(mes.Year, mes.Month));

        return null;
    }
}
