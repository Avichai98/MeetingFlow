import { describe, it, expect } from "vitest";
import { formatAverageRating } from "../rating";

// No router, no jsdom, no fake meeting. Same logic as the page had.
describe("formatAverageRating", () => {
  it("averages the ratings to one decimal", () => {
    expect(formatAverageRating([{ rating: 5 }, { rating: 4 }, { rating: 3 }])).toBe("4.0");
  });

  it("returns N/A when there is no feedback", () => {
    expect(formatAverageRating([])).toBe("N/A");
  });

  it("handles a single rating", () => {
    expect(formatAverageRating([{ rating: 1 }])).toBe("1.0");
  });

  it("returns N/A for null/undefined", () => {
    expect(formatAverageRating(undefined)).toBe("N/A");
    expect(formatAverageRating(null)).toBe("N/A");
  });

  it("rounds", () => {
    expect(formatAverageRating([{ rating: 5 }, { rating: 4 }])).toBe("4.5");
    expect(formatAverageRating([{ rating: 5 }, { rating: 4 }, { rating: 4 }])).toBe("4.3");
  });
});
