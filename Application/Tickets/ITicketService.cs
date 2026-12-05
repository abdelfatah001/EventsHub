using Application.Tickets.Dto.Response;

namespace Application.Tickets
{
    public interface ITicketService
    {
        Task GenerateTicketsAsync(int ticketTypeId, int orderItemId, int Amount);

        Task<IEnumerable<TicketResponseDto>> GetAllByTicketTypeIdAsync(int ticketTypeId);

        Task<IEnumerable<TicketResponseDto>> GetAllByOrderIdAsync(int orderId);

        Task<TicketResponseDto> GetByIdAsync(int ticketId);

        Task<TicketResponseDto?> GetByTicketCodeAsync(string ticketCode);

        Task<bool> DeactivateTicket (int ticketId); // make it used

        Task<bool> IsTicketOwnedByUserAsync(int ticketId, int userId);


    }
}
