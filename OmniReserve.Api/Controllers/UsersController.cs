using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OmniReserve.Application.Users.Commands.LoginUser;

namespace OmniReserve.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    // ... dependencias (ISender / IMediator) y endpoint Register

    [HttpPost("login")]
    [EnableRateLimiting("AuthLimit")] // El escudo táctico

}