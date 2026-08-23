# Pre-lecture homework - my notes

What I did, my answers, and the list of things that were hard.

Files I added:

| File | Part |
| --- | --- |
| [MeetingCard.test.tsx](MeetingFlow.ClientServer/MeetingFlow.Web/src/components/__tests__/MeetingCard.test.tsx) | 3 |
| [rating.ts](MeetingFlow.ClientServer/MeetingFlow.Web/src/utils/rating.ts) + [rating.test.ts](MeetingFlow.ClientServer/MeetingFlow.Web/src/utils/__tests__/rating.test.ts) | 5 |
| [RegistrationRules.cs](MeetingFlow.ClientServer/MeetingFlow.Api.Tests/Sketches/RegistrationRules.cs) + [RegistrationValidationTests.cs](MeetingFlow.ClientServer/MeetingFlow.Api.Tests/RegistrationValidationTests.cs) | 4 |
| [EndpointTestingBlockersTests.cs](MeetingFlow.ClientServer/MeetingFlow.Api.Tests/EndpointTestingBlockersTests.cs) | 4 (blockers) |

`npm test` - 9 passing. `dotnet test` - 14 passing.

---

## Part 0 - setup

Both sides run. One thing to watch out for: if you paste the vitest config into
`vite.config.ts` instead of creating a new `vitest.config.ts`, you overwrite the dev
server proxy (`/api` and `/graphql` -> `localhost:5062`) and the frontend stops talking
to the backend. They need to be two separate files.

---

## Part 1 - reading the code

### What I found in each file

**MeetingCard.tsx (line 9)** picks the badge class with a nested ternary on
`meeting.status`. Published -> `badge-published`, Draft -> `badge-draft`, anything else
-> `badge-cancelled`.

**MeetingTable.tsx (line 23)** has the exact same ternary, copy pasted. And so does
**MeetingDetailsPage.tsx (line 29)**. So the same rule lives in 3 files. If someone
changes it in one place, nothing tells you about the other two.

**MeetingDetailsPage.tsx** gets its data itself: `useParams` for the id, then
`fetchMeeting(id)` in a `useEffect`, into `useState`, with loading and error states. The
average rating is calculated inline in the middle of the render (lines 32-34).

**MeetingsPage.tsx** does the same with `fetchMeetings()`. So no, I can't render
`MeetingCard` from this page without a server - but I *can* render `MeetingCard` on its
own, because it takes its data as a prop. That's the difference between the two: the
card is testable, the page isn't (not without mocking fetch).

**RegistrationsEndpoints.cs**: it looks up or creates the Attendee by email, builds a
Registration with `RegisteredAt = DateTimeOffset.UtcNow` and `PaymentStatus = "Pending"`,
saves, returns 201. The time comes from the system clock, directly inside the handler.
There is basically no validation - it doesn't even check that the meeting exists.

**DashboardEndpoints.cs**: it loads *all* meetings into memory first, then filters with
`e.StartsAt > DateTimeOffset.UtcNow && e.Status == "Published"` in C#. Two problems for
testing: the filter needs a DbContext to get the list, and the comparison is against the
real clock. So the answer to "could you test that filter without a database" is no, not
as written. If the filter were a method taking `(IEnumerable<Meeting> meetings,
DateTimeOffset now)` it would be a pure function and trivial to test.

**Meeting.cs (line 8)**: `Status` is `public string Status { get; set; } = string.Empty;`
- a plain string, no enum. SeedData uses "Published", "Draft" and "Cancelled", but the
type doesn't say that anywhere. So "published" with a small p, "Postponed", or "" are all
valid as far as the compiler is concerned, and the frontend renders every one of them as
cancelled.

### Q1: what would I need to set up to check Published -> badge-published?

All of this, none of which is the badge:

- jsdom + React Testing Library, because the logic only exists inside a rendered component
- a `<MemoryRouter>`, because the card renders a `<Link>`
- a full `Meeting` object: 11 required fields plus a nested Venue, when the badge uses 1

That's the point of the exercise I think - the setup cost comes from the component's
dependencies, not from the logic I actually want to check.

### Q2: would a test on the registration timestamp be deterministic?

No. `DateTimeOffset.UtcNow` is called inside the handler, so the value is whatever the
system clock said at that moment and the test can't know it. The best I could do is grab
the time before and after and assert the value is between them
(`Assert.InRange`, in EndpointTestingBlockersTests). That asserts "roughly now", not a
value.

And it means the interesting tests are impossible: "registration closes once the meeting
starts", "a registration at 23:59 belongs to that day". `DashboardEndpoints` has the same
problem, its "upcoming" list depends on how long ago the seed data was written.

The fix is to inject the time - `TimeProvider` (built into .NET 8+, and there's a
`FakeTimeProvider` for tests) or a small `IClock`.

### Q3: minimum setup to test only the average rating?

As the code was: jsdom, a router with a route param, a mocked `fetchMeeting`, a
`waitFor` for the loading state to finish, and a whole `Meeting` with a feedback array -
to check one number inside a `<td>`.

Once it's a function it's `expect(formatAverageRating([{ rating: 5 }])).toBe("5.0")` and
nothing else. So the minimum setup is nothing, as long as the calculation is separate
from the page. I also made it take `{ rating: number }[]` instead of `Feedback[]`, so the
test doesn't have to invent ids, attendee ids, comments and timestamps.

---

## Part 3 - badge tests

4 tests, all passing.

**How many fields did I have to fake?** 11 required fields on Meeting, plus a Venue with
6 more (including `meetings: []`, a back reference that only exists to satisfy the type).
The card reads 6. `sessions`, `registrations` and `feedback` are required arrays it never
touches - they're there because `types/models.ts` copies the EF entities one to one.

**Could I test the badge without rendering React?** Not as it is, the logic only exists
inline in the JSX. If it was a function like `statusBadgeClass(status)` the test would be
one line, no jsdom and no router, and the 3 copies would become 1.

**Would my test catch a change?** Sort of, and this is the part that bothers me. I assert
on the text *and* the class, so swapping `badge-draft` for `badge-cancelled` fails. But
my tests only cover `MeetingCard`. Someone can fix the badge there and leave
`MeetingTable` and `MeetingDetailsPage` wrong, and my suite stays green. A test on a
shared function would cover all 3 at once.

I also added a 4th test for an unknown status ("Postponed" -> `badge-cancelled`). It
documents what the code does today, not what it should do. I'd like to ask about this in
the lecture: is it ok to write a test that pins a behaviour you think is a bug?

---

## Part 4 - registration validation

### What blocked me

1. **Nothing to call.** The handler is an anonymous lambda inside `app.MapPost(...)`.
   There's no method name. The only public thing is
   `MapRegistrationsEndpoints(this WebApplication app)`, which needs a built
   WebApplication.
2. **Only reachable over HTTP.** To run it at all I'd need
   `WebApplicationFactory<Program>`: another package, `Program` made public/partial, the
   whole DI graph booted (GraphQL included), json serialization. That's an integration
   test and it fails for a dozen reasons unrelated to the 3 rules.
3. **The database is baked in.** `Program.cs` pins
   `UseSqlite("Data Source=meetingflow_api.db")` and the handler takes the concrete
   `MeetingFlowDbContext`. Even with EF in-memory I'd seed an Attendee, a Venue and a
   Meeting just to reach one `if`. And `SeedData.Initialize` runs on startup, so tests
   would share state through a file on disk.
4. **The clock is baked in.** Same as Q2.

All 4 come down to the same thing: the rules and the plumbing live in the same lambda, so
you can't get to one without paying for the other.

### What I wish I could write

```csharp
var result = RegistrationRules.Validate(new MeetingRegistrationState("Draft", 0, 100, startsAt), now);
Assert.False(result.IsAccepted);
Assert.Equal(RegistrationRejectionReason.MeetingNotPublished, result.Reason);
```

So I wrote it. The signature:

```csharp
RegistrationValidationResult Validate(MeetingRegistrationState meeting, DateTimeOffset now)

record MeetingRegistrationState(string Status, int RegistrationCount, int VenueCapacity, DateTimeOffset StartsAt);
record RegistrationValidationResult(bool IsAccepted, RegistrationRejectionReason Reason);
```

Each choice kills one of the blockers:

- small state record instead of a Meeting entity -> no object graph (blocker 3)
- `now` as a parameter instead of UtcNow -> deterministic (blocker 4)
- returns a value instead of IResult -> the rule doesn't know about HTTP (blocker 2)
- plain static method, no async, no I/O -> callable (blocker 1)

I left it in the test project so I don't change the endpoint before the lecture. Wiring
it in would be roughly:

```csharp
var meeting = await db.Meetings.Include(m => m.Venue).Include(m => m.Registrations)
                               .FirstOrDefaultAsync(m => m.Id == request.MeetingId);
if (meeting is null) return Results.NotFound();

var state = new MeetingRegistrationState(meeting.Status, meeting.Registrations.Count,
                                         meeting.Venue.Capacity, meeting.StartsAt);
var validation = RegistrationRules.Validate(state, timeProvider.GetUtcNow());
if (!validation.IsAccepted) return Results.BadRequest(validation.Reason.ToString());
```

The endpoint keeps the I/O, the rules move somewhere I can reach them. 9 tests, ~1ms, no
database, no mocking library.

Open question for the lecture: with the rules extracted, do I still need an integration
test over HTTP for this endpoint, or is testing the rule enough?

---

## Part 5 - average rating (bonus)

Extracted to `formatAverageRating` in `src/utils/rating.ts` and used it in
`MeetingDetailsPage`, so the thing I test is the thing that runs. The 3 required cases
pass, plus null/undefined and rounding, which were awkward to reach through the page.

One thing I noticed while doing it: `.toFixed(1)` means the function returns a string,
and "N/A" is a display decision sitting inside a calculation. Maybe it should be
`averageRating(): number | null` with the formatting left to the component.

---

## Things that were hard

1. The setup depends on what the component needs, not on what I'm testing. One ternary
   cost me jsdom + a router + an 11 field fake object.
2. `types/models.ts` copies the backend entities exactly, so my fake data has fields
   nobody renders - and it'll need updating when the *database* changes, even for tests
   that don't touch those fields.
3. `Status` is a string on both sides. The frontend quietly turns anything unrecognised
   into "cancelled", and no test against the current code would call that wrong.
4. The badge rule is in 3 files, so a test on one proves nothing about the others.
5. `DateTimeOffset.UtcNow` everywhere turns "assert the value" into "assert a range".
6. Minimal API lambdas are nice to write and impossible to unit test, there's no name to
   call.
7. It's all or nothing: render the whole component / boot the whole app, or don't test
   it. There's no way to test just the decision unless someone splits it out first.
