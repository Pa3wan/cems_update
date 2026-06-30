using CEMS.Web.Services.Navigation;
using Xunit;

namespace CEMS.Tests.Navigation;

/// <summary>
/// Tests for BrowseHistoryService — PRD Section 8.4.
/// Uses a real Stack[int] under the hood, no mocks needed.
/// Note: Push() skips re-pushing if the new id equals the current top
/// (prevents double-push on page refresh), and CanGoBack requires Count > 1
/// (a count of 1 means only the current page is on the stack, nothing to go back to).
/// </summary>
public class BrowseHistoryServiceTests
{
    // ── Test 46 ──────────────────────────────────────────────────────────
    [Fact]
    public void Push_AddsToStack()
    {
        // Arrange
        var svc = new BrowseHistoryService();

        // Act
        svc.Push(5);
        svc.Push(7);

        // Assert — two distinct items pushed means CanGoBack should now be true
        Assert.True(svc.CanGoBack);
    }

    // ── Test 47 ──────────────────────────────────────────────────────────
    [Fact]
    public void CanGoBack_EmptyStack_ReturnsFalse()
    {
        // Arrange
        var svc = new BrowseHistoryService();

        // Act & Assert — fresh service, nothing pushed
        Assert.False(svc.CanGoBack);
    }

    // ── Test 48 ──────────────────────────────────────────────────────────
    [Fact]
    public void CanGoBack_TwoItems_ReturnsTrue()
    {
        // Arrange
        var svc = new BrowseHistoryService();

        // Act
        svc.Push(1);
        svc.Push(2);

        // Assert — Count is 2, which is > 1
        Assert.True(svc.CanGoBack);
    }

    // ── Test 49 ──────────────────────────────────────────────────────────
    [Fact]
    public void Pop_ReturnsLastPushed()
    {
        // Arrange — push 1 (the "previous" page), then push 2 (the "current" page)
        var svc = new BrowseHistoryService();
        svc.Push(1);
        svc.Push(2);

        // Act — Pop removes the current top (2) and would leave 1 as the new top
        int? popped = svc.Pop();

        // Assert — Stack is LIFO, so Pop returns the most recently pushed item (2)
        Assert.Equal(2, popped);
    }

    // ── Test 50 ──────────────────────────────────────────────────────────
    [Fact]
    public void Push_SameIdTwice_DoesNotDuplicate()
    {
        // Arrange
        var svc = new BrowseHistoryService();

        // Act — push the same id twice in a row (simulates a page refresh)
        svc.Push(42);
        svc.Push(42);

        // Assert — only one entry on the stack, so CanGoBack must be false
        // (Count should be 1, not 2 — the duplicate push was skipped)
        Assert.False(svc.CanGoBack);

        // Confirm Pop only returns one value, and the stack is then empty
        int? popped = svc.Pop();
        Assert.Equal(42, popped);
        Assert.Null(svc.Pop()); // nothing left
    }
}