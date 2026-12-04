using Domain.Entities;

namespace Application.Tickets
{
    public interface ITicketGenerator
    {
        Task<Ticket> GenerateTicketInstance(int ticketTypeId,int orderItemId, int order);
    }
}
