using System;
using System.Collections.Generic;

namespace NumberGuessGameApi.Models
{
    public class Game
    {
        public Guid Id { get; set; }
        public Guid PlayerId { get; set; }
        public Player Player { get; set; } = null!;
        public string NumeroSecreto { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public string Estado { get; set; } = "Active"; // Active/Finished

        public ICollection<Attempt> Attempts { get; set; } = new List<Attempt>();
    }
}
