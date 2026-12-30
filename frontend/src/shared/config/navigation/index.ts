export const HOME_VIDEOS_SECTION_ID = "home-videos";
export const VIDEO_FEED_PATH = "/feed";

export function usesLightPalette(pathname: string) {
  return pathname === "/" || pathname === "/search" || pathname === VIDEO_FEED_PATH ||
    pathname === "/shorts" || pathname.startsWith("/shorts/") ||
    pathname === "/trending" || pathname.startsWith("/trending/") || pathname === "/authors" ||
    pathname === "/profile" || pathname.startsWith("/channels/") ||
    pathname === "/settings" || pathname.startsWith("/settings/") ||
    pathname.startsWith("/video/") ||
    pathname === "/studio" || pathname.startsWith("/studio/") ||
    pathname === "/for-you" || pathname.startsWith("/for-you/");
}

export function channelPath(channelId: string) {
  return `/channels/${encodeURIComponent(channelId)}`;
}

export function isChannelId(value: string | null | undefined): value is string {
  return Boolean(value && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(value) &&
    value !== "00000000-0000-0000-0000-000000000000");
}

export const VIDEO_COMMENTS_ID = "watch-comments";
