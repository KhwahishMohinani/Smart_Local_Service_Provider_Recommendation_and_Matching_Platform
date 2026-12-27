using SmartService.Application.Bookings;
using SmartService.Domain.Enums;

namespace SmartService.Tests.Bookings;

public sealed class BookingStateMachineTests
{
    [Theory]
    [InlineData(BookingStatus.Accepted, BookingStatus.InProgress, BookingActor.Provider)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.Provider)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.Customer)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.System)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Completed, BookingActor.Provider)]
    public void CanChange_AllowsTheDocumentedTransitions(BookingStatus from, BookingStatus to, BookingActor actor)
    {
        Assert.True(BookingStateMachine.CanChange(from, to, actor));
    }

    [Theory]
    [InlineData(BookingStatus.Accepted, BookingStatus.Completed, BookingActor.Provider)]
    [InlineData(BookingStatus.Accepted, BookingStatus.InProgress, BookingActor.Customer)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Completed, BookingActor.Customer)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Cancelled, BookingActor.Customer)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Cancelled, BookingActor.Provider)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Accepted, BookingActor.Provider)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, BookingActor.Customer)]
    [InlineData(BookingStatus.Completed, BookingStatus.InProgress, BookingActor.Provider)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Accepted, BookingActor.Provider)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.InProgress, BookingActor.Provider)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Accepted, BookingActor.Provider)]
    [InlineData(BookingStatus.Accepted, BookingStatus.InProgress, BookingActor.System)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Cancelled, BookingActor.System)]
    public void CanChange_RejectsEverythingElse(BookingStatus from, BookingStatus to, BookingActor actor)
    {
        Assert.False(BookingStateMachine.CanChange(from, to, actor));
    }

    [Theory]
    [InlineData(BookingStatus.Accepted, true)]
    [InlineData(BookingStatus.InProgress, true)]
    [InlineData(BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Cancelled, false)]
    public void IsActive_MatchesTheStatusesThatHoldASlot(BookingStatus status, bool expected)
    {
        Assert.Equal(expected, BookingStateMachine.IsActive(status));
    }
}
