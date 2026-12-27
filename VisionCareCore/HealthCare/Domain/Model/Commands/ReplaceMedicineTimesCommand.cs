namespace VisionCareCore.HealthCare.Domain.Model.Commands;

/// <summary>
/// Cambia todos los horarios de un medicamento por los indicados.
/// </summary>
public record ReplaceMedicineTimesCommand(
    Guid MedicineId,
    IReadOnlyCollection<CreateMedicineTimeCommand> MedicineTimes
);
