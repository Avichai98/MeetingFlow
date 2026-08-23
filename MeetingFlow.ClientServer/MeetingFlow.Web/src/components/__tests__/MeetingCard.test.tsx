import { describe, it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import MeetingCard from "../MeetingCard";
import type { Meeting } from "../../types/models";

// The card uses 6 fields but the Meeting type made me fill in 11 + a Venue.
// sessions/registrations/feedback are never rendered here.
function makeMeeting(overrides: Partial<Meeting> = {}): Meeting {
  return {
    id: "11111111-1111-1111-1111-111111111111",
    title: "Test Meeting",
    description: "A description long enough that slice(0, 120) has something to cut.",
    status: "Published",
    startsAt: "2026-09-01T09:00:00Z",
    endsAt: "2026-09-01T17:00:00Z",
    createdAt: "2026-01-01T00:00:00Z",
    venueId: "22222222-2222-2222-2222-222222222222",
    venue: {
      id: "22222222-2222-2222-2222-222222222222",
      name: "Test Venue",
      address: "1 Test St",
      city: "Tel Aviv",
      capacity: 100,
      meetings: [],
    },
    sessions: [],
    registrations: [],
    feedback: [],
    ...overrides,
  };
}

// MemoryRouter is needed because the card renders a <Link>.
function renderCard(meeting: Meeting) {
  return render(
    <MemoryRouter>
      <MeetingCard meeting={meeting} />
    </MemoryRouter>
  );
}

describe("MeetingCard status badge", () => {
  it("renders a Published badge for a published meeting", () => {
    renderCard(makeMeeting({ status: "Published" }));

    const badge = screen.getByText("Published");
    expect(badge).toBeInTheDocument();
    expect(badge).toHaveClass("badge", "badge-published");
  });

  it("renders a Draft badge for a draft meeting", () => {
    renderCard(makeMeeting({ status: "Draft" }));

    const badge = screen.getByText("Draft");
    expect(badge).toBeInTheDocument();
    expect(badge).toHaveClass("badge", "badge-draft");
  });

  it("renders a Cancelled badge for a cancelled meeting", () => {
    renderCard(makeMeeting({ status: "Cancelled" }));

    const badge = screen.getByText("Cancelled");
    expect(badge).toBeInTheDocument();
    expect(badge).toHaveClass("badge", "badge-cancelled");
  });

  // status is a plain string, so anything unknown falls into the last branch of
  // the ternary and comes out as cancelled. Pinning what it does today, not what
  // it should do - want to ask about this in the lecture.
  it("falls back to badge-cancelled for an unknown status", () => {
    renderCard(makeMeeting({ status: "Postponed" }));

    expect(screen.getByText("Postponed")).toHaveClass("badge-cancelled");
  });
});
