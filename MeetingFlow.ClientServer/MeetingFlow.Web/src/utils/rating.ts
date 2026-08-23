// Moved out of MeetingDetailsPage so it can be tested without rendering the page.
// Takes { rating: number }[] and not Feedback[] on purpose - that's all the
// calculation needs, so a test doesn't have to build fake ids and comments.
export function formatAverageRating(feedback?: { rating: number }[] | null): string {
  if (!feedback?.length) return "N/A";

  const sum = feedback.reduce((total, f) => total + f.rating, 0);
  return (sum / feedback.length).toFixed(1);
}
