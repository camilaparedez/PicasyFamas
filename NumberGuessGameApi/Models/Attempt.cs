using System;

namespace NumberGuessGameApi.Models
{
    public class Attempt
    {
        public Guid Id { get; set; }
        public Guid GameId { get; set; }
        public Game Game { get; set; } = null!;
        public string NumeroIntentado { get; set; } = string.Empty;
        public int Famas { get; set; }
        public int Picas { get; set; }
        public DateTime FechaIntento { get; set; } = DateTime.UtcNow;
    }
}
