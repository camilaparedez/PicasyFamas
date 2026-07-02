using System;

namespace NumberGuessGameApi.DataTransferObjects
{
    public class GuessNumberResponse
    {
        public Guid GameId { get; set; }
        public string AttemptedNumber { get; set; } = string.Empty;
        public int Famas { get; set; }
        public int Picas { get; set; }
        public string Estado { get; set; } = string.Empty; // Active/Finished
        public string Mensaje { get; set; } = string.Empty;
    }
}
