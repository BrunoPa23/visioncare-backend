namespace VisionCareCore.HealthCare.Interfaces.Resources;

public class CreateMedicineResource
{
    public string Nombre { get; set; } = default!;
    public string? Description { get; set; }    
    public string? SideEffects { get; set; }    
    public string? Warnings { get; set; }       
    public string? Instruccions { get; set; }

    // Texto y no fecha: la app envia lo que leyo el OCR, que puede ser "12/2027" o "No encontrada"
    public string? ExpirationDate { get; set; }
}