const numberFormatter = new Intl.NumberFormat("ru-RU");

function pluralize(count, one, few, many) {
  const lastTwo = count % 100;
  const last = count % 10;

  if (lastTwo >= 11 && lastTwo <= 14) {
    return many;
  }
  if (last === 1) {
    return one;
  }
  if (last >= 2 && last <= 4) {
    return few;
  }
  return many;
}

export function formatViews(count) {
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

export function formatDuration(totalSeconds) {
  const safeSeconds = Math.max(0, Math.round(totalSeconds));
  const hours = Math.floor(safeSeconds / 3600);
  const minutes = Math.floor((safeSeconds % 3600) / 60);
  const seconds = safeSeconds % 60;

  const pad = (value) => value.toString().padStart(2, "0");

  if (hours > 0) {
    return `${hours}:${pad(minutes)}:${pad(seconds)}`;
  }

  return `${minutes}:${pad(seconds)}`;
}

export function formatPublishedAt(publishedAt) {
  const date = new Date(publishedAt);
  const diffMs = Math.max(0, Date.now() - date.getTime());
  const minutes = Math.floor(diffMs / 60_000);

  if (minutes < 1) {
    return "только что";
  }
  if (minutes < 60) {
    return `${minutes} мин. назад`;
  }

  const hours = Math.floor(minutes / 60);
  if (hours < 24) {
    return `${hours} ч. назад`;
  }

  const days = Math.floor(hours / 24);
  if (days < 7) {
    return `${days} дн. назад`;
  }

  return date.toLocaleDateString("ru-RU", {
    day: "numeric",
    month: "short",
  });
}

export function getInitials(name) {
  return name
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0])
    .join("")
    .toUpperCase();
}
