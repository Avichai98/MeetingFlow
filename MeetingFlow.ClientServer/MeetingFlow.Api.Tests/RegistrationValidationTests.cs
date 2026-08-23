using MeetingFlow.Api.Tests.Sketches;

namespace MeetingFlow.Api.Tests;

// The 3 scenarios from part 4, written against the extracted rule instead of the
// endpoint (see EndpointTestingBlockersTests for why not the endpoint).
public class RegistrationValidationTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 16, 12, 0, 0, TimeSpan.Zero);

    private static MeetingRegistrationState Meeting(
        string status = "Published",
        int registrationCount = 0,
        int venueCapacity = 100) =>
        new(status, registrationCount, venueCapacity, Now.AddDays(30));

    [Fact]
    public void Registering_for_a_published_meeting_succeeds()
    {
        var result = RegistrationRules.Validate(Meeting(status: "Published"), Now);

        Assert.True(result.IsAccepted);
        Assert.Equal(RegistrationRejectionReason.None, result.Reason);
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("Cancelled")]
    [InlineData("")]          // Status is a string, so these are all possible
    [InlineData("published")]
    public void Registering_for_a_meeting_that_is_not_published_is_rejected(string status)
    {
        var result = RegistrationRules.Validate(Meeting(status: status), Now);

        Assert.False(result.IsAccepted);
        Assert.Equal(RegistrationRejectionReason.MeetingNotPublished, result.Reason);
    }

    [Fact]
    public void Registering_for_a_full_meeting_is_rejected()
    {
        var result = RegistrationRules.Validate(Meeting(registrationCount: 100, venueCapacity: 100), Now);

        Assert.False(result.IsAccepted);
        Assert.Equal(RegistrationRejectionReason.VenueAtCapacity, result.Reason);
    }

    [Fact]
    public void The_last_seat_is_still_available()
    {
        // 99 of 100 - the off by one case
        var result = RegistrationRules.Validate(Meeting(registrationCount: 99, venueCapacity: 100), Now);

        Assert.True(result.IsAccepted);
    }

    [Fact]
    public void Overbooked_meetings_are_rejected()
    {
        var result = RegistrationRules.Validate(Meeting(registrationCount: 101, venueCapacity: 100), Now);

        Assert.False(result.IsAccepted);
        Assert.Equal(RegistrationRejectionReason.VenueAtCapacity, result.Reason);
    }

    [Fact]
    public void Status_is_checked_before_capacity()
    {
        // full + draft -> I want the status reason, it's the more useful one
        var result = RegistrationRules.Validate(Meeting(status: "Draft", registrationCount: 100, venueCapacity: 100), Now);

        Assert.Equal(RegistrationRejectionReason.MeetingNotPublished, result.Reason);
    }

    // These two are the ones I could not write against the endpoint at all,
    // because there UtcNow decides what time it is.

    [Fact]
    public void Registering_for_a_meeting_that_already_started_is_rejected()
    {
        var startedAnHourAgo = new MeetingRegistrationState("Published", 0, 100, Now.AddHours(-1));

        var result = RegistrationRules.Validate(startedAnHourAgo, Now);

        Assert.False(result.IsAccepted);
        Assert.Equal(RegistrationRejectionReason.MeetingAlreadyStarted, result.Reason);
    }

    [Fact]
    public void A_meeting_starting_one_second_from_now_still_accepts_registrations()
    {
        var result = RegistrationRules.Validate(new MeetingRegistrationState("Published", 0, 100, Now.AddSeconds(1)), Now);

        Assert.True(result.IsAccepted);
    }
}
