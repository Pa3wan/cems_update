namespace CEMS.Web.Services.Interfaces;

public interface IBrowseHistoryService
{
    void Push(int eventId);
    int? Pop();
    int? Peek();
    bool CanGoBack { get; }
}