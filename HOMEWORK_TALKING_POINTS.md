# Talking points - if I get asked to present

Short version to talk from. Full detail is in HOMEWORK_PRE_LECTURE_NOTES.md.

## Numbers to remember

- 9 frontend tests, 14 backend tests, all passing
- badge ternary is duplicated in **3** files (MeetingCard 9, MeetingTable 23, MeetingDetailsPage 29)
- testing one badge needed **11** fake fields + a nested Venue; the badge uses **1**
- `Status` is a **string**, not an enum, on both sides
- `DateTimeOffset.UtcNow` appears in the handler (RegistrationsEndpoints 30) and the dashboard filter (DashboardEndpoints 28)

## 30 second summary

> I wrote the badge tests and the rating tests, and I tried to test the registration
> rules. The frontend tests pass but they cost a lot of setup for very little logic. The
> backend one I couldn't do at all against the endpoint, so I extracted the rule into a
> function and tested that instead. The pattern in both cases is the same: the logic is
> fine, it's just tangled up with React or with EF and the clock, and that's what makes
> it expensive to test.

## Live demo (if they want to see it run)

```bash
cd MeetingFlow.ClientServer/MeetingFlow.Web && npm test
cd MeetingFlow.ClientServer/MeetingFlow.Api.Tests && dotnet test
```

Good thing to show side by side: `MeetingCard.test.tsx` (30 lines of fake data before
the first assert) vs `rating.test.ts` (one line per case). Same kind of logic.

## The three reflection answers, out loud

**Q1 - what do you need to test the badge?**
jsdom, a MemoryRouter because of the `<Link>`, and a full Meeting object - 11 required
fields for a rule that reads one. The setup is driven by the component's dependencies,
not by the logic.

**Q2 - is a timestamp test deterministic?**
No. UtcNow is called inside the handler so the test can't know the value. Best I can do
is assert it's between "before" and "after", which is a range, not a value. The real
tests I'd want - registration closes when the meeting starts - can't be written at all.
Fix is injecting TimeProvider or IClock.

**Q3 - minimum setup for the average rating?**
Through the page: mocked fetch, router with a param, waitFor, a whole Meeting. As a
function: nothing. That's the whole lesson in one comparison.

## Part 4 - the honest answer

I couldn't test the endpoint. Four reasons, in order of how much they blocked me:

1. the handler is an anonymous lambda inside `app.MapPost`, there's no method to call
2. so the only way in is over HTTP, which means WebApplicationFactory and booting everything
3. the DbContext is concrete and the connection string is hardcoded in Program.cs
4. UtcNow

All four are the same problem really: the rules and the I/O are in the same lambda.

So I wrote what I wished existed:

```csharp
RegistrationValidationResult Validate(MeetingRegistrationState meeting, DateTimeOffset now)
```

Small record instead of the entity, `now` passed in, returns a value instead of IResult,
no async. Then the 3 scenarios are 3 lines each.

## If they push back

**"Isn't that just moving code around to make tests easier?"**
The rule reads better too - "may this person register" is now one function you can read
top to bottom, instead of being mixed into db calls. And it's the same 3 lines whether
it's called from REST, GraphQL, or a background job.

**"Why not just use WebApplicationFactory / an integration test?"**
I'd still want one, but not for this. It's slow, it fails for unrelated reasons, and it
can't test "the meeting already started" because I can't control the clock through HTTP.
Integration test for the wiring, unit test for the rules.

**"Why is the validator in the test project?"**
On purpose - it's a sketch, and I didn't want to change the endpoint before the lecture.
The 6 line diff to actually adopt it is in my notes.

**"Your unknown-status test asserts a bug."**
Yes, deliberately. It pins current behaviour so the change is visible when someone fixes
it. I'd rather ask about this than guess - is that a reasonable thing to do, or should
that test be failing on purpose?

**"Did you test MeetingTable too?"**
No, and that's exactly my complaint. Same rule, 3 files, my test only covers one of them.

## Questions I want to ask

1. Is pinning a behaviour you think is a bug an acceptable test, or should it fail?
2. Once the rule is extracted, is an HTTP test for that endpoint still worth writing?
3. Where should the extracted rules live - next to the endpoint, or in a separate
   project with no ASP.NET/EF reference so they can't accidentally take a dependency?
4. Component tests like the badge one: worth keeping after the logic moves out, or delete
   them and test the function instead?
