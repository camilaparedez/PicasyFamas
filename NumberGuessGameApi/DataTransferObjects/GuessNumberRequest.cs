using System;
using System.ComponentModel.DataAnnotations;

namespace NumberGuessGameApi.DataTransferObjects
{
    public class GuessNumberRequest
    {
        [Required(ErrorMessage = "El id del juego es requerido.")]
        public Guid GameId { get; set; }

        [Required(ErrorMessage = "El número intentado es requerido.")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "El número debe ser exactamente de 4 dígitos.")]
        public string AttemptedNumber { get; set; } = string.Empty;
    }
}
