using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taskist.Core.Common;
using Taskist.Core.Domain.Settings;
using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Dtos.Notification;
using Taskist.Core.Dtos.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;
using Taskist.Service.Messages;
using Taskist.Service.Users;

namespace Taskist.Service.WorkItems;

public class BacklogWatcherService : IBacklogWatcherService
{
    #region Fields

    protected readonly IRepository<BacklogWatcher> _watcherRepository;
    protected readonly IRepository<User> _userRepository;
    protected readonly IUserService _userService;
    protected readonly IUserNotificationService _userNotificationService;
    protected readonly WorkItemSettings _workItemSettings;
    protected readonly ILogger<BacklogWatcherService> _logger;

    #endregion

    #region Ctor

    public BacklogWatcherService(IRepository<BacklogWatcher> watcherRepository,
        IRepository<User> userRepository,
        IUserService userService,
        IUserNotificationService userNotificationService,
        WorkItemSettings workItemSettings,
        ILogger<BacklogWatcherService> logger)
    {
        _watcherRepository = watcherRepository;
        _userRepository = userRepository;
        _userService = userService;
        _userNotificationService = userNotificationService;
        _workItemSettings = workItemSettings;
        _logger = logger;
    }

    #endregion

    #region Methods

    public bool Enabled => _workItemSettings.TaskWatchersEnabled;

    public async Task<TaskWatchState> GetStateAsync(Backlog backlog, int userId)
    {
        var state = new TaskWatchState { Enabled = Enabled };
        if (!state.Enabled || backlog == null)
            return state;

        var rows = await RowsAsync(backlog.Id);
        var implicitWatchers = WatcherRecipients.Implicit(backlog.CreatedById, backlog.AssigneeId, backlog.TesterId);

        state.Watching = WatcherRecipients.IsWatching(userId, implicitWatchers, rows);

        var users = await AllowedUsersAsync(backlog, WatcherRecipients.Watchers(implicitWatchers, rows));
        state.Watchers = users
            .Select(x => x.Name)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return state;
    }

    public async Task WatchAsync(int backlogId, int userId)
    {
        await SetAsync(backlogId, userId, true, WatchSource.Manual, true);
    }

    public async Task UnwatchAsync(int backlogId, int userId)
    {
        await SetAsync(backlogId, userId, false, WatchSource.Manual, true);
    }

    public async Task AutoWatchAsync(int backlogId, int userId, WatchSource source)
    {
        if (!Enabled || backlogId <= 0 || userId <= 0)
            return;

        try
        {
            await SetAsync(backlogId, userId, true, source, false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not add user {UserId} as a watcher of task {TaskId}", userId, backlogId);
        }
    }

    public async Task NotifyAsync(Backlog backlog, TaskWatchNotice notice)
    {
        if (!Enabled || backlog == null || notice == null || string.IsNullOrWhiteSpace(notice.Detail))
            return;

        try
        {
            var rows = await RowsAsync(backlog.Id);
            var implicitWatchers = WatcherRecipients.Implicit(backlog.CreatedById, backlog.AssigneeId, backlog.TesterId);
            var ids = WatcherRecipients.Resolve(implicitWatchers, rows, notice.ActorId, notice.AlsoNotify, notice.Skip);
            if (ids.Count == 0)
                return;

            var users = await AllowedUsersAsync(backlog, ids);
            if (users.Count == 0)
                return;

            var message = string.IsNullOrWhiteSpace(notice.ActorName)
                ? notice.Detail
                : $"{notice.Detail} · {notice.ActorName}";

            await _userNotificationService.NotifyAsync(new UserNotificationRequest
            {
                UserIds = users.Select(x => x.Id).ToList(),
                Type = notice.Type,
                Title = $"#{backlog.Id} {backlog.Title}",
                Message = message,
                Url = $"~/Backlog/Edit/{backlog.Id}",
                Email = _workItemSettings.TaskWatcherEmail
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not notify the watchers of task {TaskId}", backlog.Id);
        }
    }

    #endregion

    #region Utilities

    private async Task<List<BacklogWatcher>> RowsAsync(int backlogId)
    {
        return await _watcherRepository.Table
            .Where(x => x.BacklogId == backlogId)
            .ToListAsync();
    }

    private async Task SetAsync(int backlogId, int userId, bool watching, WatchSource source, bool overrideChoice)
    {
        var row = await _watcherRepository.Table.FirstOrDefaultAsync(x => x.BacklogId == backlogId && x.UserId == userId);
        if (row == null)
        {
            await _watcherRepository.InsertAsync(new BacklogWatcher
            {
                BacklogId = backlogId,
                UserId = userId,
                Watching = watching,
                Source = (int)source,
                CreatedOn = DateTime.UtcNow
            });
            return;
        }

        if (row.Watching == watching || !overrideChoice)
            return;

        row.Watching = watching;
        row.Source = (int)source;
        await _watcherRepository.UpdateAsync(row);
    }

    private async Task<List<User>> AllowedUsersAsync(Backlog backlog, IReadOnlyList<int> ids)
    {
        if (ids.Count == 0)
            return [];

        var users = await _userRepository.Table
            .Where(x => ids.Contains(x.Id) && !x.Deleted && !x.Locked)
            .ToListAsync();

        var allowed = new List<User>();
        foreach (var user in users)
        {
            var mapping = await _userService.GetProjectMapping(user.Id, backlog.ProjectId);
            if (mapping == null)
                continue;

            if (mapping.CanViewOthersTask || backlog.AssigneeId == user.Id || backlog.TesterId == user.Id)
                allowed.Add(user);
        }

        return allowed;
    }

    #endregion
}
