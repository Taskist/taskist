using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taskist.Core.Common;
using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Dtos.Notification;
using Taskist.Core.Enums;
using Taskist.Data.Repository;
using Taskist.Service.Messages;

namespace Taskist.Service.WorkItems;

public class MentionService : IMentionService
{
    #region Fields

    protected readonly IRepository<User> _userRepository;
    protected readonly ITaskViewerService _taskViewerService;
    protected readonly IBacklogWatcherService _backlogWatcherService;
    protected readonly IUserNotificationService _userNotificationService;
    protected readonly IMessageService _messageService;
    protected readonly INotificationChannelService _notificationChannelService;
    protected readonly ILogger<MentionService> _logger;

    #endregion

    #region Ctor

    public MentionService(IRepository<User> userRepository,
        ITaskViewerService taskViewerService,
        IBacklogWatcherService backlogWatcherService,
        IUserNotificationService userNotificationService,
        IMessageService messageService,
        INotificationChannelService notificationChannelService,
        ILogger<MentionService> logger)
    {
        _userRepository = userRepository;
        _taskViewerService = taskViewerService;
        _backlogWatcherService = backlogWatcherService;
        _userNotificationService = userNotificationService;
        _messageService = messageService;
        _notificationChannelService = notificationChannelService;
        _logger = logger;
    }

    #endregion

    #region Methods

    public async Task<IList<User>> GetCandidatesAsync(Backlog backlog, int currentUserId, string? term, int take = 8)
    {
        var viewers = await _taskViewerService.GetViewersAsync(backlog);
        var search = term?.Trim() ?? string.Empty;

        return viewers
            .Where(x => x.Id != currentUserId)
            .Where(x => search.Length == 0
                        || x.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || (x.Email ?? string.Empty).StartsWith(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Name.StartsWith(search, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .ToList();
    }

    public async Task<IList<User>> ResolveAsync(Backlog backlog, string? comment, int authorId)
    {
        var ids = MentionText.ParseUserIds(comment).Where(x => x != authorId).ToList();
        if (ids.Count == 0)
            return [];

        return await _taskViewerService.FilterViewersAsync(backlog, ids);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetNamesAsync(IEnumerable<string?> texts)
    {
        var ids = texts.SelectMany(MentionText.ParseUserIds).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string>();

        var users = await _userRepository.Table
            .Where(x => ids.Contains(x.Id))
            .ToListAsync();

        return users.ToDictionary(x => x.Id, x => x.Name);
    }

    public async Task NotifyAsync(Backlog backlog, IList<User> mentioned, int authorId, string authorName, string excerpt)
    {
        var recipients = (mentioned ?? []).Where(x => x.Id != authorId).GroupBy(x => x.Id).Select(x => x.First()).ToList();
        if (backlog == null || recipients.Count == 0)
            return;

        try
        {
            await _userNotificationService.NotifyAsync(new UserNotificationRequest
            {
                UserIds = recipients.Select(x => x.Id).ToList(),
                Type = NotificationType.Mentioned,
                Title = $"#{backlog.Id} {backlog.Title}",
                Message = $"{authorName} mentioned you: {excerpt}",
                Url = $"~/Backlog/Edit/{backlog.Id}"
            });

            foreach (var user in recipients)
                await _messageService.EmailMentionAsync(backlog, user, authorName, excerpt);

            var names = string.Join(", ", recipients.Select(x => x.Name));
            await _notificationChannelService.TaskUpdatesAsync(recipients.Select(x => new ChatTaskUpdateDto
            {
                Name = x.Name,
                Email = x.Email,
                TaskId = backlog.Id,
                TaskTitle = backlog.Title,
                Message = $"{authorName} mentioned {names}: {excerpt}",
                ProjectId = backlog.ProjectId,
                Event = ChatEvent.Mentioned
            }).ToList());

            foreach (var user in recipients)
                await _backlogWatcherService.AutoWatchAsync(backlog.Id, user.Id, WatchSource.Mentioned);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not notify the users mentioned on task {TaskId}", backlog.Id);
        }
    }

    #endregion
}
