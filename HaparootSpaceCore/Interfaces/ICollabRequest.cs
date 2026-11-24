using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;

namespace HaparootSpaceCore.Interfaces
{
    public enum CollabSubmitResult
    {
        Saved = 0,
        TooMany = 1,
        Error = 2
    }

    public interface ICollabRequest
    {
        Task<CollabSubmitResult> Submit(CollabFormViewModel model, string? senderIp);
        Task<IEnumerable<CollabRequest>> GetAll(int take = 200);
        Task<bool> MarkRead(int id);
        Task<bool> Delete(int id);
        Task<int> CountUnread();
    }
}
