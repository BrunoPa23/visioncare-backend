using System.ComponentModel.DataAnnotations;

namespace VisionCareCore.User.Interfaces.REST.Resources;

public record SignUpResource(
    // La misma regla de correo que usa la app
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [StringLength(255, ErrorMessage = "El correo admite hasta 255 caracteres.")]
    [RegularExpression(@"^[^\s@]+@[^\s@]+\.[^\s@.]{2,}$", ErrorMessage = "El correo no es válido.")]
    string Email,

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    string Password,

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    string Name,

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(100, ErrorMessage = "El apellido admite hasta 100 caracteres.")]
    string LastName,

    // Anulable para distinguir "no se envio" de una fecha real
    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    DateTime? Birthday,

    [Required(ErrorMessage = "El nivel de discapacidad visual es obligatorio.")]
    string VisualImpairment
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Birthday < new DateTime(1900, 1, 1) || Birthday > DateTime.UtcNow)
        {
            yield return new ValidationResult("La fecha de nacimiento no es válida.", [nameof(Birthday)]);
        }
    }
}
