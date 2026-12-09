using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmniReserve.Application.Rooms.Commands.CreateRoom;
using OmniReserve.Application.Rooms.Queries.GetRoomById;

namespace OmniReserve.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("GlobalLimit")] // C. Aplicación de la regla
public class RoomsController : ControllerBase
{
    /// <summary>
    /// Obtiene la lista completa de habitaciones del hotel.
    /// </summary>
    /// <returns>Una lista de habitaciones disponibles u ocupadas.</returns>

    private readonly ISender _sender;

    public RoomsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomCommand command)
    {
        // Se envía el objeto a MediatR, este buscará a su Handler
        var roomId = await _sender.Send(command);

        // Se retorna HTTP 200 OK incluyendo la data en formato JSON automáticamente
        return Ok(roomId);
    }

[HttpGet("{id}")]
    public async Task<IActionResult> GetRoom(Guid id)
    {
        // Se debe instanciar explícitamente el Query llenando sus propiedades
        var query = new GetRoomByIdQuery { RoomId = id };
        
        var result = await _sender.Send(query);
        
        return Ok(result);
    }
[HttpGet]
    [ProducesResponseType(typeof(List<RoomResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetRooms()
    {
        // ... Lógica del controlador (mediator.Send)
    }
 /// <summary>
    /// Registra una nueva habitación en el sistema.
    /// </summary>
    /// <param name="command">Estructura de datos JSON con el Número, Tipo y Precio.</param>
    /// <returns>El identificador único de la habitación recién creada.</returns>
    /// <remarks>
    /// Ejemplo de cuerpo (body):
    /// 
    ///     POST /api/rooms
    ///     {
    ///        "roomNumber": "202",
    ///        "type": 2,
    ///        "pricePerNight": 250.0
    ///     }
    ///     
    /// </remarks>
 [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomCommand command)
    {
        // ... Lógica del controlador
    }
}