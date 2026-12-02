using Taskist.Core.Enums;

namespace Taskist.Core.Common;

public static class TaskLinkRules
{
    #region Methods

    public static (int SourceId, int TargetId, TaskLinkType Type) ToStored(int taskId, int otherTaskId, TaskLinkRelation relation)
    {
        return relation switch
        {
            TaskLinkRelation.Blocks => (taskId, otherTaskId, TaskLinkType.Blocks),
            TaskLinkRelation.BlockedBy => (otherTaskId, taskId, TaskLinkType.Blocks),
            TaskLinkRelation.Duplicates => (taskId, otherTaskId, TaskLinkType.Duplicates),
            TaskLinkRelation.DuplicatedBy => (otherTaskId, taskId, TaskLinkType.Duplicates),
            _ => (taskId, otherTaskId, TaskLinkType.RelatesTo)
        };
    }

    public static TaskLinkRelation RelationFor(int taskId, int sourceId, TaskLinkType type)
    {
        var outgoing = taskId == sourceId;
        return type switch
        {
            TaskLinkType.Blocks => outgoing ? TaskLinkRelation.Blocks : TaskLinkRelation.BlockedBy,
            TaskLinkType.Duplicates => outgoing ? TaskLinkRelation.Duplicates : TaskLinkRelation.DuplicatedBy,
            _ => TaskLinkRelation.RelatesTo
        };
    }

    public static TaskLinkError? Validate(int sourceId, int targetId, TaskLinkType type,
        IEnumerable<(int SourceId, int TargetId, TaskLinkType Type)> existing)
    {
        if (sourceId == targetId)
            return TaskLinkError.Self;

        var links = existing.ToList();
        if (links.Any(x => SamePair(x.SourceId, x.TargetId, sourceId, targetId)))
            return TaskLinkError.Exists;

        if (type == TaskLinkType.Blocks)
        {
            var blocks = links.Where(x => x.Type == TaskLinkType.Blocks).Select(x => (x.SourceId, x.TargetId));
            if (WouldCreateBlockLoop(sourceId, targetId, blocks))
                return TaskLinkError.Loop;
        }

        return null;
    }

    public static bool WouldCreateBlockLoop(int blockerId, int blockedId, IEnumerable<(int BlockerId, int BlockedId)> blocks)
    {
        if (blockerId == blockedId)
            return true;

        var next = blocks
            .GroupBy(x => x.BlockerId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.BlockedId).ToList());

        var seen = new HashSet<int> { blockedId };
        var queue = new Queue<int>();
        queue.Enqueue(blockedId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!next.TryGetValue(current, out var blockedByCurrent))
                continue;

            foreach (var id in blockedByCurrent)
            {
                if (id == blockerId)
                    return true;
                if (seen.Add(id))
                    queue.Enqueue(id);
            }
        }

        return false;
    }

    public static bool IsOpen(int statusGroupId)
    {
        return statusGroupId != (int)StatusGroup.Resolved && statusGroupId != (int)StatusGroup.Archived;
    }

    #endregion

    #region Utilities

    private static bool SamePair(int a1, int b1, int a2, int b2) => (a1 == a2 && b1 == b2) || (a1 == b2 && b1 == a2);

    #endregion
}
