using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniReserve.Domain.Constants;
using OmniReserve.Application.Reservations.Queries.GetAllReservations;

namespace OmniReserve.API.Controllers;

public partial class ReservationsController // Asumiendo clase parcial o continuación
{
    [HttpGet("all")]
    [Authorize(Roles = Roles.Admin)] // EL BLOQUEO: Solo usuarios con el Claim "Admin" pasarán
    public async Task<IActionResult> GetAllReservations()
    {
        var query = new GetAllReservationsQuery();
        var reservations = await _mediator.Send(query);
        
        return Ok(reservations);
    }
}