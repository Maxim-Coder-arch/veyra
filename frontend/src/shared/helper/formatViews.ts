import { pluralize } from "./pluralize";

const numberFormatter = new Intl.NumberFormat("ru-RU");

export function formatViews(count: number) {
  if (count >= 1_000_000) {
    const value = (count / 1_000_000).toFixed(1).replace(".", ",");
    return `${value} млн просмотров`;
  }

  if (count >= 10_000) {
    return `${Math.round(count / 1000)} тыс. просмотров`;
  }

  return `${numberFormatter.format(count)} ${pluralize(
    count,
    "просмотр",
    "просмотра",
    "просмотров",
  )}`;
}
