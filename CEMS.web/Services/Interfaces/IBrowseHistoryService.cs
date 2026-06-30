namespace CEMS.Web.Services.Interfaces;

public interface IBrowseHistoryService
{
    void Push(int eventId);
    int? Pop();
    bool CanGoBack { get; }
}