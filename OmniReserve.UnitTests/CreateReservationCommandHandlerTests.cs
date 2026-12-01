using NSubstitute;
using Xunit;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Application.Reservations.Commands.CreateReservation;
using OmniReserve.Domain.Entities;

namespace OmniReserve.UnitTests;

public class CreateReservationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenValidCommand_ReturnsNewReservationIdAndSaves()
    {
   
        var reservationRepoMock = Substitute.For<IReservationRepository>();

        var command = new CreateReservationCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(3));

        reservationRepoMock
            .IsRoomAvailableAsync(command.RoomId, command.StartDate, command.EndDate)
            .Returns(true);

        var handler = new CreateReservationCommandHandler(reservationRepoMock);
    }
}