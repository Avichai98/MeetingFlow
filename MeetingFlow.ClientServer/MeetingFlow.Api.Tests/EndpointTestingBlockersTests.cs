using MeetingFlow.Api.Models;

namespace MeetingFlow.Api.Tests;

// Part 4 - what stopped me from testing POST /api/registrations directly:
//
// 1. There is nothing to call. The handler is an anonymous lambda inside
//    app.MapPost("/api/registrations", async (...) => { ... }). The only public
//    thing is MapRegistrationsEndpoints(this WebApplication app), and that needs
//    a built WebApplication.
// 2. So the only way in is over HTTP: WebApplicationFactory<Program>, extra
//    package, make Program public/partial, boot the whole DI graph including the
//    GraphQL server, serialize json. That is an integration test and it would
//    fail for reasons that have nothing to do with my 3 rules.
// 3. The db is fixed in Program.cs (UseSqlite("Data Source=meetingflow_api.db"))
//    and the handler takes MeetingFlowDbContext directly. Even in memory I'd have
//    to seed an Attendee + Venue + Meeting to reach one if. SeedData also runs on
//    startup so tests would share state through a file.
// 4. RegisteredAt = DateTimeOffset.UtcNow, so I can't control the time. Second
//    test below is as close as I could get.
//
// The two tests here pass. They're not really testing the app, they're showing
// the cost.
public class EndpointTestingBlockersTests
{
    [Fact]
    public void Building_one_scenario_with_the_real_models_takes_a_whole_object_graph()
    {
        // "a Draft meeting with 2 of 2 seats taken"
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = "Test Venue",
            Address = "1 Test St",
            City = "Tel Aviv",
            Capacity = 2
        };

        var meeting = new Meeting
        {
            Id = Guid.NewGuid(),
            Title = "Draft Meeting",
            Description = "...",
            Status = "Draft",
            StartsAt = DateTimeOffset.UtcNow.AddDays(30),
            EndsAt = DateTimeOffset.UtcNow.AddDays(31),
            CreatedAt = DateTimeOffset.UtcNow,
            VenueId = venue.Id,
            Venue = venue,
            Registrations =
            {
                new Registration { Id = Guid.NewGuid(), AttendeeId = Guid.NewGuid(), TicketType = "Standard", PaymentStatus = "Paid" },
                new Registration { Id = Guid.NewGuid(), AttendeeId = Guid.NewGuid(), TicketType = "Standard", PaymentStatus = "Paid" }
            }
        };

        // and the rules only care about these 4:
        Assert.Equal("Draft", meeting.Status);
        Assert.Equal(2, meeting.Registrations.Count);
        Assert.Equal(2, meeting.Venue.Capacity);
        Assert.True(meeting.StartsAt > DateTimeOffset.UtcNow);

        // same thing in RegistrationValidationTests:
        // new MeetingRegistrationState("Draft", 2, 2, Now.AddDays(30))
    }

    [Fact]
    public void A_UtcNow_timestamp_can_only_be_asserted_as_a_range()
    {
        var before = DateTimeOffset.UtcNow;
        var registration = new Registration { RegisteredAt = DateTimeOffset.UtcNow }; // like the endpoint does
        var after = DateTimeOffset.UtcNow;

        Assert.InRange(registration.RegisteredAt, before, after);

        // what I want instead:
        // Assert.Equal(clock.UtcNow, registration.RegisteredAt);
        // needs the handler to take TimeProvider/IClock instead of calling UtcNow.
    }
}
