using Application.Tickets;
using Domain.Interfaces;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventsHub.Tests.Services
{
    public class GenerateTicketsTests
    {
        private readonly Mock<ITicketRepo> _ticketRepo;

        public readonly ITicketGenerator _ticketGenerator;

        public GenerateTicketsTests()
        {
            _ticketRepo = new Mock<ITicketRepo>();
            _ticketGenerator = new TicketGenerator(_ticketRepo.Object); 
        }

        [Fact]
        public async Task GenerateTicketInstance_ShouldReturnTicketWithCorrectProperties()
        {
            // Arrange
            int ticketTypeId = 1;
            int orderItemId = 2;
            int order = 3;

            _ticketRepo.Setup(repo => repo.IsCodeUniqueAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var ticket = await _ticketGenerator.GenerateTicketInstance(ticketTypeId, orderItemId, order);

            // Assert
            Assert.Equal(ticketTypeId, ticket.TicketTypeId);
            Assert.Equal(orderItemId, ticket.OrderItemId);
            Assert.Equal("Sold", ticket.Status.ToString());
            Assert.NotNull(ticket.TicketCode);
        }


    }
}
