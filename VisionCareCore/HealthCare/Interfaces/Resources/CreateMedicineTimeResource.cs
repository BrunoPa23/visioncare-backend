using System.ComponentModel.DataAnnotations;
using VisionCareCore.HealthCare.Domain.Model.ValueObjects;

namespace VisionCareCore.HealthCare.Interfaces.Resources;

public class CreateMedicineTimeResource : IValidatableObject
{
    // Sin tildes, tal como los guarda y los interpreta la app
    private static readonly HashSet<string> DiasPermitidos =
        ["Lunes", "Martes", "Miercoles", "Jueves", "Viernes", "Sabado", "Domingo"];

    public Guid MedicineId { get; set; }

    [Required(ErrorMessage = "El día es obligatorio.")]
    public string Day { get; set; } = default!;

    [EnumDataType(typeof(Type_Remember), ErrorMessage = "El tipo de recordatorio no es válido.")]
    public Type_Remember TypeRemember { get; set; }

    [EnumDataType(typeof(Foods), ErrorMessage = "La comida no es válida.")]
    public Foods? Foods { get; set; }

    public TimeOnly? SpecificTime { get; set; }

    [EnumDataType(typeof(Interval), ErrorMessage = "El intervalo no es válido.")]
    public Interval? Interval { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!DiasPermitidos.Contains(Day))
        {
            yield return new ValidationResult(
                $"El día debe ser uno de estos: {string.Join(", ", DiasPermitidos)}.", [nameof(Day)]);
        }

        // Cada tipo de recordatorio necesita su propio dato
        switch (TypeRemember)
        {
            case Type_Remember.specific_time when SpecificTime is null:
                yield return new ValidationResult("Falta la hora del recordatorio.", [nameof(SpecificTime)]);
                break;
            case Type_Remember.foods when Foods is null:
                yield return new ValidationResult("Falta la comida del recordatorio.", [nameof(Foods)]);
                break;
            case Type_Remember.interval when Interval is null:
                yield return new ValidationResult("Falta el intervalo del recordatorio.", [nameof(Interval)]);
                break;
        }
    }
}
