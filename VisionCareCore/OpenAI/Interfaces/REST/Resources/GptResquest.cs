using System.ComponentModel.DataAnnotations;

namespace VisionCareCore.OpenAI.Interfaces.REST.Resources
{
    public record GptRequest
    {
        // Cada caracter se paga en tokens: alcanza para el texto de una caja, no para un prospecto entero
        public const int MaxTexto = 2000;

        [Required(ErrorMessage = "El tipo de consulta es obligatorio.")]
        [AllowedValues("que_es", "efectos_secundarios", "instrucciones", "advertencias",
            ErrorMessage = "El tipo de consulta debe ser que_es, efectos_secundarios, instrucciones o advertencias.")]
        public string Tipo { get; init; } = string.Empty;

        [Required(ErrorMessage = "El texto es obligatorio.")]
        [StringLength(MaxTexto, ErrorMessage = "El texto admite hasta 2000 caracteres.")]
        public string Texto { get; init; } = string.Empty;
    }
}
