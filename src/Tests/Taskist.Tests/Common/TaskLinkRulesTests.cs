using Taskist.Core.Common;
using Taskist.Core.Enums;

namespace Taskist.Tests.Common;

public class TaskLinkRulesTests
{
    #region ToStored / RelationFor

    [Theory]
    [InlineData(TaskLinkRelation.Blocks, 1, 2, TaskLinkType.Blocks)]
    [InlineData(TaskLinkRelation.BlockedBy, 2, 1, TaskLinkType.Blocks)]
    [InlineData(TaskLinkRelation.Duplicates, 1, 2, TaskLinkType.Duplicates)]
    [InlineData(TaskLinkRelation.DuplicatedBy, 2, 1, TaskLinkType.Duplicates)]
    [InlineData(TaskLinkRelation.RelatesTo, 1, 2, TaskLinkType.RelatesTo)]
    public void ToStored_OrientsTheLinkFromTheBlockerOrDuplicate(TaskLinkRelation relation, int source, int target, TaskLinkType type)
    {
        Assert.Equal((source, target, type), TaskLinkRules.ToStored(1, 2, relation));
    }

    [Theory]
    [InlineData(TaskLinkRelation.Blocks)]
    [InlineData(TaskLinkRelation.BlockedBy)]
    [InlineData(TaskLinkRelation.Duplicates)]
    [InlineData(TaskLinkRelation.DuplicatedBy)]
    [InlineData(TaskLinkRelation.RelatesTo)]
    public void RelationFor_RoundTripsFromBothEnds(TaskLinkRelation relation)
    {
        var (source, _, type) = TaskLinkRules.ToStored(1, 2, relation);

        Assert.Equal(relation, TaskLinkRules.RelationFor(1, source, type));
    }

    [Fact]
    public void RelationFor_TheOtherTaskSeesTheReverse()
    {
        Assert.Equal(TaskLinkRelation.BlockedBy, TaskLinkRules.RelationFor(2, 1, TaskLinkType.Blocks));
        Assert.Equal(TaskLinkRelation.DuplicatedBy, TaskLinkRules.RelationFor(2, 1, TaskLinkType.Duplicates));
        Assert.Equal(TaskLinkRelation.RelatesTo, TaskLinkRules.RelationFor(2, 1, TaskLinkType.RelatesTo));
    }

    #endregion

    #region Validate

    [Fact]
    public void Validate_SelfLink_IsRejected()
    {
        Assert.Equal(TaskLinkError.Self, TaskLinkRules.Validate(3, 3, TaskLinkType.RelatesTo, []));
    }

    [Theory]
    [InlineData(1, 2, TaskLinkType.Blocks)]
    [InlineData(2, 1, TaskLinkType.RelatesTo)]
    [InlineData(2, 1, TaskLinkType.Duplicates)]
    public void Validate_PairAlreadyLinked_IsRejected_WhateverTheTypeOrDirection(int source, int target, TaskLinkType type)
    {
        var existing = new[] { (1, 2, TaskLinkType.RelatesTo) };

        Assert.Equal(TaskLinkError.Exists, TaskLinkRules.Validate(source, target, type, existing));
    }

    [Fact]
    public void Validate_NewPair_IsAccepted()
    {
        var existing = new[] { (1, 2, TaskLinkType.Blocks) };

        Assert.Null(TaskLinkRules.Validate(2, 3, TaskLinkType.Blocks, existing));
    }

    [Fact]
    public void Validate_IndirectBlockLoop_IsRejected()
    {
        var existing = new[] { (1, 2, TaskLinkType.Blocks), (2, 3, TaskLinkType.Blocks) };

        Assert.Equal(TaskLinkError.Loop, TaskLinkRules.Validate(3, 1, TaskLinkType.Blocks, existing));
    }

    [Fact]
    public void Validate_NonBlockingLinks_NeverFormALoop()
    {
        var existing = new[] { (1, 2, TaskLinkType.Blocks), (2, 3, TaskLinkType.Blocks) };

        Assert.Null(TaskLinkRules.Validate(3, 1, TaskLinkType.RelatesTo, existing));
        Assert.Null(TaskLinkRules.Validate(3, 1, TaskLinkType.Duplicates, existing));
    }

    #endregion

    #region WouldCreateBlockLoop

    [Fact]
    public void Loop_FoundThroughALongChain()
    {
        var blocks = Enumerable.Range(1, 50).Select(i => (i, i + 1));

        Assert.True(TaskLinkRules.WouldCreateBlockLoop(51, 1, blocks));
        Assert.False(TaskLinkRules.WouldCreateBlockLoop(1, 51, blocks));
    }

    [Fact]
    public void Loop_ExistingCycleElsewhere_DoesNotHangOrMisfire()
    {
        var blocks = new[] { (5, 6), (6, 5), (1, 2) };

        Assert.False(TaskLinkRules.WouldCreateBlockLoop(1, 3, blocks));
        Assert.True(TaskLinkRules.WouldCreateBlockLoop(2, 1, blocks));
    }

    [Fact]
    public void Loop_DiamondShape_IsNotALoop()
    {
        var blocks = new[] { (1, 2), (1, 3), (2, 4), (3, 4) };

        Assert.False(TaskLinkRules.WouldCreateBlockLoop(1, 4, blocks));
        Assert.True(TaskLinkRules.WouldCreateBlockLoop(4, 1, blocks));
    }

    #endregion

    #region IsOpen

    [Theory]
    [InlineData(StatusGroup.New, true)]
    [InlineData(StatusGroup.InProgress, true)]
    [InlineData(StatusGroup.ReOpened, true)]
    [InlineData(StatusGroup.Resolved, false)]
    [InlineData(StatusGroup.Archived, false)]
    public void IsOpen_UntilResolvedOrArchived(StatusGroup group, bool open)
    {
        Assert.Equal(open, TaskLinkRules.IsOpen((int)group));
    }

    #endregion
}
