using Museum.Abstractions;
using Museum.Behavioral.Observer;
using Museum.Models;

namespace Museum.Behavioral.Mediator;

public interface IBookingMediator
{
    Ticket? RequestSale(string visitor, IDiscount discount);
    bool RequestCancellation(Ticket ticket);
}

public sealed class BookingMediator(IReversibleTicketService ticketOffice, IAdmissionBoard admission)
    : IBookingMediator
{
    public Ticket? RequestSale(string visitor, IDiscount discount)
    {
        var ticket = ticketOffice.TrySell(visitor, discount);
        if (ticket is not null)
            admission.Update(ticket, sold: true, occupied: ticketOffice.GetTickets().Count);
        return ticket;
    }

    public bool RequestCancellation(Ticket ticket)
    {
        if (!ticketOffice.Cancel(ticket))
            return false;

        admission.Update(ticket, sold: false, occupied: ticketOffice.GetTickets().Count);
        return true;
    }
}

public interface IBookingDesk
{
    Ticket? Book(string visitor, IDiscount discount);
    bool Cancel(Ticket ticket);
}

public sealed class BookingDesk(IBookingMediator mediator) : IBookingDesk
{
    public Ticket? Book(string visitor, IDiscount discount) => mediator.RequestSale(visitor, discount);
    public bool Cancel(Ticket ticket) => mediator.RequestCancellation(ticket);
}
