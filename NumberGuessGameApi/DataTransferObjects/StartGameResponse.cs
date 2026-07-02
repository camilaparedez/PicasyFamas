using System;

namespace NumberGuessGameApi.DataTransferObjects
{
    public class StartGameResponse
    {
        public Guid GameId { get; set; }
        public Guid PlayerId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
