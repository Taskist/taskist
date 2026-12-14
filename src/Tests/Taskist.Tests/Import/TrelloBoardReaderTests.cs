using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class TrelloBoardReaderTests
{
    #region Helpers

    private const string Board = """
    {
      "name": "Mobile",
      "lists": [ { "id": "L1", "name": "Doing", "closed": false }, { "id": "L2", "name": "Old", "closed": true } ],
      "labels": [ { "id": "B1", "name": "bug", "color": "red" }, { "id": "B2", "name": "", "color": "green" } ],
      "members": [ { "id": "M1", "fullName": "Kiran Rao", "username": "kiran" } ],
      "checklists": [
        { "id": "C1", "idCard": "65a1b2c3d4e5f60718293a4b", "name": "Steps", "pos": 1,
          "checkItems": [ { "name": "Repro", "state": "complete", "pos": 1 }, { "name": "Fix", "state": "incomplete", "pos": 2 } ] }
      ],
      "cards": [
        { "id": "65a1b2c3d4e5f60718293a4b", "name": "Crash on start", "desc": "It crashes.", "idList": "L1",
          "idLabels": ["B1", "B2"], "idMembers": ["M1"], "due": "2026-12-20T12:00:00.000Z", "closed": false,
          "shortUrl": "https://trello.test/c/abc" },
        { "id": "65a1b2c3d4e5f60718293a4c", "name": "Archived card", "desc": "", "idList": "L1", "closed": true },
        { "id": "65a1b2c3d4e5f60718293a4d", "name": "In archived list", "desc": "", "idList": "L2", "closed": false }
      ],
      "actions": [
        { "type": "commentCard", "date": "2026-12-02T10:00:00.000Z", "memberCreator": { "fullName": "Ana" },
          "data": { "text": "second", "card": { "id": "65a1b2c3d4e5f60718293a4b" } } },
        { "type": "commentCard", "date": "2026-12-01T10:00:00.000Z", "memberCreator": { "fullName": "Kiran Rao" },
          "data": { "text": "first", "card": { "id": "65a1b2c3d4e5f60718293a4b" } } },
        { "type": "updateCard", "date": "2026-12-01T11:00:00.000Z", "data": { "card": { "id": "65a1b2c3d4e5f60718293a4b" } } }
      ]
    }
    """;

    #endregion

    [Fact]
    public void Read_FlattensCardsIntoRows_SkippingArchived()
    {
        var table = TrelloBoardReader.Read(Board);

        var row = Assert.Single(table.Rows);
        string Cell(string header) => table.Cell(0, table.Headers.ToList().IndexOf(header));

        Assert.Equal("Crash on start", Cell(TrelloBoardReader.Title));
        Assert.Equal("Doing", Cell(TrelloBoardReader.List));
        Assert.Equal("bug, green", Cell(TrelloBoardReader.Labels));
        Assert.Equal("Kiran Rao", Cell(TrelloBoardReader.Member));
        Assert.Equal("https://trello.test/c/abc", Cell(TrelloBoardReader.CardUrl));
        Assert.Equal("It crashes.\n\n### Steps\n- [x] Repro\n- [ ] Fix", Cell(TrelloBoardReader.Description));
        Assert.Equal(2, table.Headers.Count(h => h == TrelloBoardReader.Comment));
        Assert.Equal("2026-12-01T10:00:00.000Z;Kiran Rao;first", row[10]);
        Assert.Equal("2026-12-02T10:00:00.000Z;Ana;second", row[11]);
    }

    [Fact]
    public void Read_IncludeArchived_KeepsEveryCard()
    {
        Assert.Equal(3, TrelloBoardReader.Read(Board, includeArchived: true).Rows.Count);
    }

    [Fact]
    public void CreatedFromId_ReadsTheTimestampInTheId()
    {
        Assert.Equal("2024-01-12T21:44:35Z", TrelloBoardReader.CreatedFromId("65a1b2c3d4e5f60718293a4b"));
        Assert.Equal("", TrelloBoardReader.CreatedFromId("xyz"));
    }

    [Fact]
    public void LooksLikeBoard_RequiresCardsAndLists()
    {
        Assert.True(TrelloBoardReader.LooksLikeBoard(Board));
        Assert.False(TrelloBoardReader.LooksLikeBoard("{\"cards\": []}"));
        Assert.False(TrelloBoardReader.LooksLikeBoard("Key,Title"));
        Assert.False(TrelloBoardReader.LooksLikeBoard("{ broken"));
    }
}
