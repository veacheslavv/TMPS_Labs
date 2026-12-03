using Museum.Abstractions;
using Museum.Behavioral.Mediator;
using Museum.Models;

namespace Museum.Behavioral.Command;

public interface IMuseumCommand
{
    bool Execute();
    bool Undo();
}

public sealed class SellTicketCommand(IBookingDesk desk, string visitor, IDiscount discount) : IMuseumCommand
{
    private Ticket? _ticket;

    public bool Execute()
    {
        if (_ticket is not null)
            return false;

        _ticket = desk.Book(visitor, discount);
        return _ticket is not null;
    }

    public bool Undo()
    {
        if (_ticket is null || !desk.Cancel(_ticket))
            return false;

        _ticket = null;
        return true;
    }
}

public sealed class CommandHistory
{
    private readonly Stack<IMuseumCommand> _completed = new();

    public bool Execute(IMuseumCommand command)
    {
        if (!command.Execute())
            return false;

        _completed.Push(command);
        return true;
    }

    public bool UndoLast()
    {
        if (!_completed.TryPeek(out var command) || !command.Undo())
            return false;

        _completed.Pop();
        return true;
    }
}
