using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using Xunit;

namespace OmniReserve.IntegrationTests;

public class RoomsControllerTests
{
    [Fact]
    public async Task GetRooms_ReturnsOk()
    {
        // 1. Arrange
        var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        // 2. Act
        var response = await client.GetAsync("/api/rooms");

        // 3. Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
public async Task GetRoomById_WhenRoomDoesNotExist_ReturnsNotFound()
{
    // Arrange
    var factory = new WebApplicationFactory<Program>();
    var client = factory.CreateClient();
    var fakeId = Guid.NewGuid(); // Un ID que es imposible que exista

    // Act
    var response = await client.GetAsync($"/api/rooms/{fakeId}");

    // Assert
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
}
}