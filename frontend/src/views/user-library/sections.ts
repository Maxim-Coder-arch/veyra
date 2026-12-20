const sections = {
  history: "История просмотров",
  liked: "Понравившиеся",
  subscriptions: "Подписки",
  commented: "Вы комментировали",
  uploads: "Ваши видео",
} as const;

export type LibrarySectionId = keyof typeof sections;

export const librarySections: LibrarySectionId[] = ["history", "liked", "subscriptions", "commented", "uploads"];

export function isLibrarySection(section: string): section is LibrarySectionId {
  return Object.hasOwn(sections, section);
}

export function librarySectionTitle(section: LibrarySectionId) {
  return sections[section];
}
