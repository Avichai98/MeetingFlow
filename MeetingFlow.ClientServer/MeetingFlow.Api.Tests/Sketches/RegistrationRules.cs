namespace MeetingFlow.Api.Tests.Sketches;

// Part 4 sketch - what I'd want the registration validation to look like.
// Kept it in the test project so the endpoint stays as-is for the lecture.
//
// Why it's shaped like this:
//  - takes the 4 facts the rules need, not a Meeting entity, so a test doesn't
//    have to build a Venue + Registrations + VenueId + InternalNotes graph
//  - takes `now` as a parameter instead of calling DateTimeOffset.UtcNow
//  - returns a result instead of IResult, so the rule doesn't know about HTTP
//  - no async, no db, so the tests need zero setup

public record MeetingRegistrationState(
    string Status,
    int RegistrationCount,
    int VenueCapacity,
    DateTimeOffset StartsAt);

public enum RegistrationRejectionReason
{
    None,
    MeetingNotPublished,
    VenueAtCapacity,
    MeetingAlreadyStarted
}

public record RegistrationValidationResult(bool IsAccepted, RegistrationRejectionReason Reason)
{
    public static readonly RegistrationValidationResult Accepted = new(true, RegistrationRejectionReason.None);

    public static RegistrationValidationResult Rejected(RegistrationRejectionReason reason) => new(false, reason);
}

public static class RegistrationRules
{
    public static RegistrationValidationResult Validate(MeetingRegistrationState meeting, DateTimeOffset now)
    {
        if (meeting.Status != "Published")
            return RegistrationValidationResult.Rejected(RegistrationRejectionReason.MeetingNotPublished);

        if (meeting.StartsAt <= now)
            return RegistrationValidationResult.Rejected(RegistrationRejectionReason.MeetingAlreadyStarted);

        if (meeting.RegistrationCount >= meeting.VenueCapacity)
            return RegistrationValidationResult.Rejected(RegistrationRejectionReason.VenueAtCapacity);

        return RegistrationValidationResult.Accepted;
    }
}
