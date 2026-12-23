export interface CaptionPreference {
  enabled: boolean;
  language: string;
}

export function initialCaptionIndex(tracks: readonly { language?: string; default?: boolean }[], preference: CaptionPreference) {
  if (!preference.enabled || tracks.length === 0) return -1;

  const language = preference.language.toLowerCase();
  const exact = tracks.findIndex((track) => track.language?.toLowerCase() === language);
  if (exact >= 0) return exact;

  const family = language.split("-")[0];
  const localized = tracks.findIndex((track) => track.language?.toLowerCase().split("-")[0] === family);
  if (localized >= 0) return localized;

  const defaultTrack = tracks.findIndex((track) => track.default);
  return defaultTrack >= 0 ? defaultTrack : 0;
}
