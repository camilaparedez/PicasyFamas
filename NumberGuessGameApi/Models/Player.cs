using System;
using System.Collections.Generic;

namespace NumberGuessGameApi.Models
{
    public class Player
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public int Edad { get; set; }
        public string Correo { get; set; } = string.Empty;
        public string Contraseña { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public ICollection<Game> Games { get; set; } = new List<Game>();
    }
}
