export function comparison(current: number | null, previous: number | null | undefined) {
  if (current === null || previous == null) return null;
  const difference = current - previous;
  return { difference, percent: previous === 0 ? null : difference / Math.abs(previous) };
}

const integer = new Intl.NumberFormat("ru");
const decimal = new Intl.NumberFormat("ru", { maximumFractionDigits: 1 });
const signedNumber = new Intl.NumberFormat("ru", { maximumFractionDigits: 1, signDisplay: "exceptZero" });
export const percentage = new Intl.NumberFormat("ru", { style: "percent", maximumFractionDigits: 1, signDisplay: "exceptZero" });
export const date = new Intl.DateTimeFormat("ru", { day: "numeric", month: "short", timeZone: "UTC" });
export const timestamp = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeStyle: "short", timeZone: "UTC" });

export function metricValue(metric: string, value: number | null, signed = false) {
  if (value === null) return "—";
  if (metric === "watchSeconds") {
    const minutes = value / 60;
    const inHours = Math.abs(minutes) >= 60;
    return `${(signed ? signedNumber : decimal).format(inHours ? minutes / 60 : minutes)} ${inHours ? "ч" : "мин"}`;
  }

  return (signed ? signedNumber : integer).format(value);
}
