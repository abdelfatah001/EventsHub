using Application.EventOccurences;
using Application.Events;
using Application.Orders;
using Application.Tickets;
using Application.Tickets.Dto.Response;
using Application.TicketTypes;
using Application.TicketTypes.Dto.Request;
using Application.TicketTypes.Dto.Respond;
using AutoMapper;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.UserControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketController : BaseController
    {
        private readonly ITicketTypeService _ticketTypeService;
        private readonly ITicketService _ticketService;
        private readonly IEventService _eventService;
        private readonly IOrderService _orderService;
        private readonly IEventOccurenceService _eventOccurenceService;

        public TicketController
            (ITicketTypeService ticketTypeService, ITicketService ticketService, IEventService eventService, IOrderService orderService, IEventOccurenceService eventOccurenceService)
        {
            _ticketTypeService = ticketTypeService;
            _ticketService = ticketService;
            _eventService = eventService;
            _orderService = orderService;
            _eventOccurenceService = eventOccurenceService;
        }

        [HttpPost("AddTicketType")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> AddTicketTypeAsync([FromBody] AddTicketTypeDto ticketType)
        {
            if (ticketType is null)
                return BadRequest("Ticket type cannot be null.");

            var userId = GetAuthenticatedUserId();

            if (! await _eventOccurenceService.IsOrganizerOwnsOccurence(userId ?? 0, ticketType.OccurenceId))
                return Forbid();

            var addedTicketType = await _ticketTypeService.AddAsync(ticketType);

            return CreatedAtAction(nameof(GetTicketTypeByIdByOrganizerAsync), 
                new { ticketTypeId = addedTicketType.Id }, addedTicketType);
        }

        [HttpPut("UpdateTicketType/{ticketTypeId}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> UpdateTicketTypeAsync([FromRoute] int ticketTypeId, [FromBody] UpdateTicketTypeDto ticketType)
        {
            if (ticketType is null)
                return BadRequest("Ticket type cannot be null.");


            var userId = GetAuthenticatedUserId();

            if (!await _ticketTypeService.IsOrganizerOwnsTicketType(userId ?? 0, ticketTypeId))
                return Forbid();


            await _ticketTypeService.UpdateAsync(ticketTypeId, ticketType);

            return NoContent();
        }

        [HttpGet("GetTicketTypesByOccurenceIdForAdminAndUser/{occurenceId}")]
        [Authorize(Roles = "Admin,User")]
        public async Task<ActionResult<IEnumerable<TicketTypeResponseDto>>>
            GetTicketTypesByOccurenceIdForAdminAndUserAsync([FromRoute] int occurenceId)
        {
            var ticketTypes = await _ticketTypeService.GetTicketTypesByOccurenceIdAsync(occurenceId);

            return Ok(ticketTypes);
        }


        [HttpGet("GetTicketTypesByOccurenceIdForOrganizer/{occurenceId}")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<IEnumerable<TicketTypeResponseDto>>>
            GetTicketTypesByOccurenceIdForOrganizerAsync([FromRoute] int occurenceId)
        {
            var OrgaganizerId = GetAuthenticatedUserId();

            var occurence = await _eventOccurenceService.GetByIdAsync(occurenceId);

            if (occurence is null)
                return NotFound("Event occurence not found.");

            if (!await _eventService.IsOrganizerOwnsEvent(OrgaganizerId ?? 0, occurence.EventId))
                return Forbid();

            var ticketTypes = await _ticketTypeService.GetTicketTypesByOccurenceIdAsync(occurenceId);
            return Ok(ticketTypes);
        }


        [HttpGet("GetTicketTypeByIdForAdminAndUser/{ticketTypeId}")]
        [Authorize(Roles = "Admin,User")]
        public async Task<ActionResult<TicketTypeResponseDto>> GetTicketTypeByIdForAdminAndUserAsync([FromRoute] int ticketTypeId)
        {
            var ticketType = await _ticketTypeService.GetByIdAsync(ticketTypeId);

            if (ticketType is null) 
                return NotFound("Ticket type not found.");

            return Ok(ticketType);
        }

        [HttpGet("GetTicketTypeByIdByOrganizer/{ticketTypeId}")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<TicketTypeResponseDto>> GetTicketTypeByIdByOrganizerAsync([FromRoute] int ticketTypeId)
        {
            var OrgaganizerId = GetAuthenticatedUserId();

            if (!await _ticketTypeService.IsOrganizerOwnsTicketType(OrgaganizerId ?? 0, ticketTypeId))
                return Forbid();

            var ticketType = await _ticketTypeService.GetByIdAsync(ticketTypeId);

            if (ticketType is null)
                return NotFound("Ticket type not found.");

            return Ok(ticketType);
        }

        [HttpGet("GetOrderTicketsByOrderIdForAdmin/{orderId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<TicketResponseDto>>>
            GetOrderTicketsByOrderIdForAdminAsync([FromRoute] int orderId)
        {
            var tickets = await _ticketService.GetAllByOrderIdAsync(orderId);

            return Ok(tickets);
        }


        [HttpGet("GetOrderTicketsByOrderIdForUser/{orderId}")]
        [Authorize(Roles = "User")]
        public async Task<ActionResult<IEnumerable<TicketResponseDto>>>
            GetOrderTicketsByOrderIdForUserAsync([FromRoute] int orderId)
        {
            var userId = GetAuthenticatedUserId();

            if (!await _orderService.IsOrderOwnedByUserAsync(orderId, userId ?? 0))
                return Forbid();

            // Check if the authenticated user owns the order
            var tickets = await _ticketService.GetAllByOrderIdAsync(orderId);

            if (tickets is null)
                return NotFound("Tickets are not found.");

            return Ok(tickets);
        }

        [HttpGet("GetTicketByIdForAdminAsync/{ticketId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TicketResponseDto>>
            GetTicketByIdForAdminAsync([FromRoute] int ticketId)
        {
            var tickets = await _ticketService.GetByIdAsync(ticketId);

            if (tickets is null)
                return NotFound("Tickets are not found.");

            return Ok(tickets);
        }


        [HttpGet("GetTicketByTicketCodeForAdminAsync/{TicketCode}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TicketResponseDto>>
            GetTicketByTicketCodeIdForAdminAsync([FromRoute] string TicketCode)
        {
            var ticket = await _ticketService.GetByTicketCodeAsync(TicketCode);

            if (ticket is null)
                return NotFound("Ticket is not found.");

            return Ok(ticket);
        }


        [HttpGet("GetTicketByIdForUserAsync/{ticketId}")]
        [Authorize(Roles = "User")]
        public async Task<ActionResult<TicketResponseDto>>
            GetTicketByIdForUserAsync([FromRoute] int ticketId)
        {
            var userId = GetAuthenticatedUserId();

            if (!await _ticketService.IsTicketOwnedByUserAsync(ticketId, userId ?? 0))
                return Forbid();

            // Check if the authenticated user owns the order
            var ticket = await _ticketService.GetByIdAsync(ticketId);

            if (ticket is null)
                return NotFound("Ticket is not found.");

            return Ok(ticket);
        }
    }

}
