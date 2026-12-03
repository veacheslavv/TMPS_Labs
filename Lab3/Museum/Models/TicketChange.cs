namespace Museum.Models;

public sealed record TicketChange(string Visitor, decimal Price, bool Sold, int Occupied);
