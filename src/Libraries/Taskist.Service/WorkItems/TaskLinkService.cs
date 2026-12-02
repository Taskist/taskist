using System.Net;
using Microsoft.EntityFrameworkCore;
using Taskist.Core.Common;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Dtos.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;

namespace Taskist.Service.WorkItems;

public class TaskLinkService : ITaskLinkService
{
    #region Fields

    protected readonly IRepository<BacklogLink> _linkRepository;
    protected readonly IRepository<BacklogComment> _backlogCommentRepository;

    #endregion

    #region Ctor

    public TaskLinkService(IRepository<BacklogLink> linkRepository,
        IRepository<BacklogComment> backlogCommentRepository)
    {
        _linkRepository = linkRepository;
        _backlogCommentRepository = backlogCommentRepository;
    }

    #endregion

    #region Methods

    public async Task<IList<TaskLinkItem>> GetLinksAsync(int taskId)
    {
        var links = await _linkRepository.Table
            .Include(x => x.Source).ThenInclude(x => x.Status)
            .Include(x => x.Target).ThenInclude(x => x.Status)
            .Where(x => (x.SourceId == taskId && !x.Target.Deleted) || (x.TargetId == taskId && !x.Source.Deleted))
            .ToListAsync();

        return links
            .Select(x => new TaskLinkItem
            {
                LinkId = x.Id,
                Relation = TaskLinkRules.RelationFor(taskId, x.SourceId, (TaskLinkType)x.LinkType),
                Other = x.SourceId == taskId ? x.Target : x.Source
            })
            .OrderBy(x => x.Relation)
            .ThenBy(x => x.Other.Id)
            .ToList();
    }

    public async Task<BacklogLink?> GetByIdAsync(int linkId)
    {
        return await _linkRepository.Table.FirstOrDefaultAsync(x => x.Id == linkId);
    }

    public async Task<TaskLinkError?> AddAsync(Backlog task, Backlog other, TaskLinkRelation relation, int userId)
    {
        var (sourceId, targetId, type) = TaskLinkRules.ToStored(task.Id, other.Id, relation);

        var pair = await _linkRepository.Table
            .Where(x => (x.SourceId == sourceId && x.TargetId == targetId) || (x.SourceId == targetId && x.TargetId == sourceId))
            .Select(x => new { x.SourceId, x.TargetId, x.LinkType })
            .ToListAsync();

        var existing = pair.Select(x => (x.SourceId, x.TargetId, (TaskLinkType)x.LinkType)).ToList();
        if (type == TaskLinkType.Blocks)
        {
            var blocks = await _linkRepository.Table
                .Where(x => x.LinkType == (int)TaskLinkType.Blocks && !x.Source.Deleted && !x.Target.Deleted)
                .Select(x => new { x.SourceId, x.TargetId })
                .ToListAsync();
            existing.AddRange(blocks.Select(x => (x.SourceId, x.TargetId, TaskLinkType.Blocks)));
        }

        var error = TaskLinkRules.Validate(sourceId, targetId, type, existing);
        if (error != null)
            return error;

        await _linkRepository.InsertAsync(new BacklogLink
        {
            SourceId = sourceId,
            TargetId = targetId,
            LinkType = (int)type,
            CreatedById = userId,
            CreatedOn = DateTime.UtcNow
        });

        await AddHistoryAsync("Linked", task, other, relation, userId);
        return null;
    }

    public async Task<bool> RemoveAsync(BacklogLink link, int taskId, int userId)
    {
        if (link == null || (link.SourceId != taskId && link.TargetId != taskId))
            return false;

        var task = link.SourceId == taskId ? link.Source : link.Target;
        var other = link.SourceId == taskId ? link.Target : link.Source;
        var relation = TaskLinkRules.RelationFor(taskId, link.SourceId, (TaskLinkType)link.LinkType);

        await _linkRepository.DeleteAsync(link);
        await AddHistoryAsync("Link removed", task, other, relation, userId);
        return true;
    }

    public async Task<IList<(int TaskId, Backlog Blocker)>> GetOpenBlockersAsync(IList<int> taskIds)
    {
        if (taskIds == null || taskIds.Count == 0)
            return [];

        var ids = taskIds.Distinct().ToList();
        var rows = await _linkRepository.Table
            .Include(x => x.Source).ThenInclude(x => x.Status)
            .Where(x => x.LinkType == (int)TaskLinkType.Blocks && ids.Contains(x.TargetId) && !x.Source.Deleted)
            .ToListAsync();

        return rows
            .Where(x => TaskLinkRules.IsOpen(x.Source.Status?.GroupId ?? 0))
            .Select(x => (x.TargetId, x.Source))
            .ToList();
    }

    public async Task<IList<Backlog>> GetOpenBlockedTasksAsync(int taskId)
    {
        var rows = await _linkRepository.Table
            .Include(x => x.Target).ThenInclude(x => x.Status)
            .Where(x => x.LinkType == (int)TaskLinkType.Blocks && x.SourceId == taskId && !x.Target.Deleted)
            .ToListAsync();

        return rows
            .Where(x => TaskLinkRules.IsOpen(x.Target.Status?.GroupId ?? 0))
            .Select(x => x.Target)
            .OrderBy(x => x.Id)
            .ToList();
    }

    #endregion

    #region Utilities

    private async Task AddHistoryAsync(string action, Backlog task, Backlog other, TaskLinkRelation relation, int userId)
    {
        var (sourceId, _, type) = TaskLinkRules.ToStored(task.Id, other.Id, relation);
        var reverse = TaskLinkRules.RelationFor(other.Id, sourceId, type);

        await _backlogCommentRepository.InsertAsync(new List<BacklogComment>
        {
            History(task.Id, userId, $"{action}: {Phrase(relation)} #{other.Id} {WebUtility.HtmlEncode(other.Title)}"),
            History(other.Id, userId, $"{action}: {Phrase(reverse)} #{task.Id} {WebUtility.HtmlEncode(task.Title)}")
        });
    }

    private static BacklogComment History(int taskId, int userId, string text) => new()
    {
        BacklogId = taskId,
        CreatedById = userId,
        CreatedOn = DateTime.UtcNow,
        Comment = text.Length > 4000 ? text[..4000] : text,
        SystemComment = true
    };

    private static string Phrase(TaskLinkRelation relation) => relation switch
    {
        TaskLinkRelation.Blocks => "blocks",
        TaskLinkRelation.BlockedBy => "is blocked by",
        TaskLinkRelation.Duplicates => "duplicates",
        TaskLinkRelation.DuplicatedBy => "is duplicated by",
        _ => "relates to"
    };

    #endregion
}
