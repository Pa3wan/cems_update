using CEMS.Web.Services.Interfaces;

namespace CEMS.Web.Services.Navigation;

public class BrowseHistoryService : IBrowseHistoryService
{
    private readonly Stack<int> _history = new();

    public bool CanGoBack => _history.Count > 1;

    public void Push(int eventId)
    {
        if (_history.Count > 0 && _history.Peek() == eventId)
            return;

        _history.Push(eventId);
    }

    public int? Pop()
    {
        if (_history.Count == 0)
            return null;

        return _history.Pop();
    }

    public int? Peek()
    {
        if (_history.Count == 0)
            return null;

        return _history.Peek();
    }
}