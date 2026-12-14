const MOCK_NOW = Date.UTC(2026, 11, 14, 10, 0, 0);

export function daysAgo(days: number) {
  return new Date(MOCK_NOW - days * 24 * 60 * 60 * 1000).toISOString();
}
