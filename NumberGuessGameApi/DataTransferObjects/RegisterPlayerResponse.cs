namespace NumberGuessGameApi.DataTransferObjects
{
    public class RegisterPlayerResponse
    {
        public string Token { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
    }
}
