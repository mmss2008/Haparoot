using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HaparootSpaceCore.Services
{
    public class CollabRequestServices : ICollabRequest
    {
        public const int MaxPerIpPerDay = 3;
        public const int MaxPerPhonePerDay = 2;

        private readonly HaparotContext _context;
        private readonly ILogger<CollabRequestServices> _logger;

        public CollabRequestServices(HaparotContext context, ILogger<CollabRequestServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CollabSubmitResult> Submit(CollabFormViewModel model, string? senderIp)
        {
            try
            {
                var phone = PersianText.NormalizePhone(model.PhoneNumber);
                var since = DateTime.UtcNow.AddDays(-1);

                // Flood protection on top of the HTTP rate limiter.
                var byIp = senderIp is null ? 0 : await _context.CollabRequests.IgnoreQueryFilters()
                    .CountAsync(c => c.SenderIp == senderIp && c.CreatedAt >= since);
                var byPhone = await _context.CollabRequests.IgnoreQueryFilters()
                    .CountAsync(c => c.PhoneNumber == phone && c.CreatedAt >= since);
                if (byIp >= MaxPerIpPerDay || byPhone >= MaxPerPhonePerDay)
                    return CollabSubmitResult.TooMany;

                _context.CollabRequests.Add(new CollabRequest
                {
                    Name = model.Name.Trim(),
                    PhoneNumber = phone,
                    Kind = Enum.IsDefined(model.Kind) ? model.Kind : CollabKind.Other,
                    Message = model.Message.Trim(),
                    SenderIp = senderIp,
                    CreatedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
                return CollabSubmitResult.Saved;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save collab request.");
                return CollabSubmitResult.Error;
            }
        }

        public async Task<IEnumerable<CollabRequest>> GetAll(int take = 200)
        {
            try
            {
                return await _context.CollabRequests.AsNoTracking()
                    .OrderBy(c => c.IsRead).ThenByDescending(c => c.CreatedAt)
                    .Take(Math.Clamp(take, 1, 1000))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load collab requests.");
                return Enumerable.Empty<CollabRequest>();
            }
        }

        public async Task<bool> MarkRead(int id)
        {
            try
            {
                var item = await _context.CollabRequests.FirstOrDefaultAsync(c => c.Id == id);
                if (item is null)
                    return false;
                item.IsRead = true;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark collab request {Id} as read.", id);
                return false;
            }
        }

        public async Task<bool> Delete(int id)
        {
            try
            {
                var item = await _context.CollabRequests.FirstOrDefaultAsync(c => c.Id == id);
                if (item is null)
                    return false;
                item.IsDeleted = true;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete collab request {Id}.", id);
                return false;
            }
        }

        public async Task<int> CountUnread()
        {
            try
            {
                return await _context.CollabRequests.CountAsync(c => !c.IsRead);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to count collab requests.");
                return 0;
            }
        }
    }
}
