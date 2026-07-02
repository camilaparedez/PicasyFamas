using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NumberGuessGameApi.Data;
using NumberGuessGameApi.DataTransferObjects;
using NumberGuessGameApi.Models;
using ESCMB.GameCore;

namespace NumberGuessGameApi.Services
{
    public class GameService : IGameService
    {
        private readonly GameDbContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly IGameEngine _gameEngine;

        public GameService(GameDbContext dbContext, IConfiguration configuration, IGameEngine gameEngine)
        {
            _dbContext = dbContext;
            _configuration = configuration;
            _gameEngine = gameEngine;
        }

        public async Task<RegisterPlayerResponse> RegisterPlayerAsync(RegisterPlayerRequest request)
        {
            // Valida que el correo no exista en la BD
            var exists = await _dbContext.Players.AnyAsync(p => p.Correo.ToLower() == request.Email.ToLower());
            if (exists)
            {
                throw new InvalidOperationException("El correo electrónico ya se encuentra registrado.");
            }

            var player = new Player
            {
                Id = Guid.NewGuid(),
                Nombre = request.Firstname,
                Apellido = request.Lastname,
                Edad = request.Age,
                Correo = request.Email,
                Contraseña = HashPassword(request.Password),
                FechaCreacion = DateTime.UtcNow
            };

            _dbContext.Players.Add(player);
            await _dbContext.SaveChangesAsync();

            var token = GenerateJwtToken(player);
            return new RegisterPlayerResponse { Token = token };
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            var player = await _dbContext.Players.FirstOrDefaultAsync(p => p.Correo.ToLower() == request.Email.ToLower());
            if (player == null || !VerifyPassword(request.Password, player.Contraseña))
            {
                return null;
            }

            var token = GenerateJwtToken(player);
            return new LoginResponse { Token = token };
        }

        public async Task<StartGameResponse> StartGameAsync(Guid playerId)
        {
            // Verifica si el jugador tiene un juego activo
            var activeGame = await _dbContext.Games
                .FirstOrDefaultAsync(g => g.PlayerId == playerId && g.Estado == "Active");

            if (activeGame != null)
            {
                throw new InvalidOperationException("Ya tienes un juego activo. Debes terminarlo para iniciar uno nuevo.");
            }

            // Genera un número aleatorio de 4 dígitos (sin repetir)
            string secret = GenerateSecretNumber();

            var game = new Game
            {
                Id = Guid.NewGuid(),
                PlayerId = playerId,
                NumeroSecreto = secret,
                FechaCreacion = DateTime.UtcNow,
                Estado = "Active"
            };

            _dbContext.Games.Add(game);
            await _dbContext.SaveChangesAsync();

            return new StartGameResponse
            {
                GameId = game.Id,
                PlayerId = game.PlayerId,
                CreatedAt = game.FechaCreacion
            };
        }

        public async Task<GuessNumberResponse> GuessNumberAsync(Guid playerId, GuessNumberRequest request)
        {
            var game = await _dbContext.Games
                .Include(g => g.Attempts)
                .FirstOrDefaultAsync(g => g.Id == request.GameId && g.PlayerId == playerId);

            if (game == null)
            {
                throw new KeyNotFoundException("Juego no encontrado o no pertenece a este jugador.");
            }

            if (game.Estado == "Finished")
            {
                throw new InvalidOperationException("El juego ya ha finalizado.");
            }

            string guess = request.AttemptedNumber;

            // Validar que sean 4 dígitos sin repetir
            if (string.IsNullOrWhiteSpace(guess) || guess.Length != 4 || !guess.All(char.IsDigit))
            {
                throw new ArgumentException("El número intentado debe constar de exactamente 4 dígitos.");
            }

            if (guess.Distinct().Count() != 4)
            {
                throw new ArgumentException("El número intentado no debe tener dígitos repetidos.");
            }

            // =========================================================================
            // IMPORTANTE: No se implementa la lógica matemática de picas y famas directamente.
            // Se simula el uso del paquete NuGet ESCMB.GameCore invocando su interfaz ficticia IGameEngine.
            // =========================================================================
            var (famas, picas) = _gameEngine.Evaluate(game.NumeroSecreto, guess);

            // Registrar el intento
            var attempt = new Attempt
            {
                Id = Guid.NewGuid(),
                GameId = game.Id,
                NumeroIntentado = guess,
                Famas = famas,
                Picas = picas,
                FechaIntento = DateTime.UtcNow
            };

            _dbContext.Attempts.Add(attempt);

            string mensaje = $"Intento registrado. Famas: {famas}, Picas: {picas}.";

            // Si obtiene 4 famas, marca el juego como Finished y retorna éxito
            if (famas == 4)
            {
                game.Estado = "Finished";
                mensaje = "¡Felicidades! Has descubierto el número secreto y ganado el juego.";
            }

            await _dbContext.SaveChangesAsync();

            return new GuessNumberResponse
            {
                GameId = game.Id,
                AttemptedNumber = guess,
                Famas = famas,
                Picas = picas,
                Estado = game.Estado,
                Mensaje = mensaje
            };
        }

        private string GenerateSecretNumber()
        {
            var digits = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            var rng = new Random();
            var secretDigits = new List<int>();

            for (int i = 0; i < 4; i++)
            {
                int index = rng.Next(digits.Count);
                secretDigits.Add(digits[index]);
                digits.RemoveAt(index);
            }

            return string.Join("", secretDigits);
        }

        private string GenerateJwtToken(Player player)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var secretKey = _configuration["Jwt:Secret"] ?? "SuperSecretKeyForPicasYFamasGame12345!";
            var key = Encoding.UTF8.GetBytes(secretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, player.Id.ToString()),
                    new Claim(ClaimTypes.Email, player.Correo)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                Issuer = _configuration["Jwt:Issuer"] ?? "NumberGuessGameApi",
                Audience = _configuration["Jwt:Audience"] ?? "NumberGuessGameApi",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        private bool VerifyPassword(string password, string hashedPassword)
        {
            return HashPassword(password) == hashedPassword;
        }
    }
}

namespace ESCMB.GameCore
{
    // Interfaz ficticia que simula la provista por el paquete NuGet ESCMB.GameCore
    public interface IGameEngine
    {
        (int Famas, int Picas) Evaluate(string secret, string guess);
    }

    // Implementación ficticia para que el proyecto sea ejecutable
    public class FictitiousGameEngine : IGameEngine
    {
        public (int Famas, int Picas) Evaluate(string secret, string guess)
        {
            if (secret == guess)
            {
                return (4, 0);
            }

            int famas = 0;
            int picas = 0;

            for (int i = 0; i < 4; i++)
            {
                if (guess[i] == secret[i])
                {
                    famas++;
                }
                else if (secret.Contains(guess[i]))
                {
                    picas++;
                }
            }

            return (famas, picas);
        }
    }
}
