using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NumberGuessGameApi.DataTransferObjects;
using NumberGuessGameApi.Services;

namespace NumberGuessGameApi.Controllers
{
    [ApiController]
    [Route("api/game/v1")]
    public class GameController : ControllerBase
    {
        private readonly IGameService _gameService;
        private readonly ILogger<GameController> _logger;

        public GameController(IGameService gameService, ILogger<GameController> logger)
        {
            _gameService = gameService;
            _logger = logger;
        }

        [HttpPost("register")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RegisterPlayerResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterPlayerRequest request)
        {
            _logger.LogInformation("Intento de registro de jugador con correo: {Email}", request.Email);

            try
            {
                var response = await _gameService.RegisterPlayerAsync(request);
                _logger.LogInformation("Jugador registrado con éxito con correo: {Email}", request.Email);
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Fallo en registro de jugador: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al registrar jugador.");
                return StatusCode(500, new { message = "Ocurrió un error inesperado." });
            }
        }

        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LoginResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            _logger.LogInformation("Intento de login para correo: {Email}", request.Email);

            try
            {
                var response = await _gameService.LoginAsync(request);
                if (response == null)
                {
                    _logger.LogWarning("Fallo de autenticación para correo: {Email}", request.Email);
                    return BadRequest(new { message = "Credenciales incorrectas." });
                }

                _logger.LogInformation("Inicio de sesión exitoso para correo: {Email}", request.Email);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al intentar iniciar sesión.");
                return StatusCode(500, new { message = "Ocurrió un error inesperado." });
            }
        }

        [Authorize]
        [HttpPost("start")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(StartGameResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> StartGame()
        {
            var playerId = GetPlayerIdFromClaims();
            if (playerId == Guid.Empty)
            {
                _logger.LogWarning("Intento de iniciar juego no autorizado. Claims no válidos.");
                return Unauthorized(new { message = "No autorizado. Token no válido." });
            }

            _logger.LogInformation("Jugador {PlayerId} solicitó iniciar un nuevo juego.", playerId);

            try
            {
                var response = await _gameService.StartGameAsync(playerId);
                _logger.LogInformation("Juego {GameId} iniciado para el jugador {PlayerId}.", response.GameId, playerId);
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Error al iniciar juego para el jugador {PlayerId}: {Message}", playerId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al iniciar juego para jugador {PlayerId}.", playerId);
                return StatusCode(500, new { message = "Ocurrió un error inesperado." });
            }
        }

        [Authorize]
        [HttpPost("guess")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GuessNumberResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Guess([FromBody] GuessNumberRequest request)
        {
            var playerId = GetPlayerIdFromClaims();
            if (playerId == Guid.Empty)
            {
                _logger.LogWarning("Intento de adivinar no autorizado.");
                return Unauthorized(new { message = "No autorizado. Token no válido." });
            }

            _logger.LogInformation("Jugador {PlayerId} realizó intento en juego {GameId}: {AttemptedNumber}", 
                playerId, request.GameId, request.AttemptedNumber);

            try
            {
                var response = await _gameService.GuessNumberAsync(playerId, request);
                _logger.LogInformation("Resultado de intento para juego {GameId}: {Message}", request.GameId, response.Mensaje);
                return Ok(response);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Juego {GameId} no encontrado para jugador {PlayerId}: {Message}", 
                    request.GameId, playerId, ex.Message);
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Argumento inválido en intento del jugador {PlayerId} para juego {GameId}: {Message}", 
                    playerId, request.GameId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Operación inválida en intento del jugador {PlayerId} para juego {GameId}: {Message}", 
                    playerId, request.GameId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al procesar intento para juego {GameId}.", request.GameId);
                return StatusCode(500, new { message = "Ocurrió un error inesperado." });
            }
        }

        private Guid GetPlayerIdFromClaims()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var playerId))
            {
                return playerId;
            }
            return Guid.Empty;
        }
    }
}
