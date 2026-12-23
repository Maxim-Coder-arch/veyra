import type { VideoContentType } from "@/entities/video";

export interface CommentsLocation {
  search: string;
  contentType?: VideoContentType;
  status: "published" | "deleted";
  reply: "all" | "answered" | "unanswered";
  sort: "new" | "old";
  page: number;
  focus?: string;
}

export const COMMENTS_PATH = "/studio/comments";
export const MAX_COMMENT_SEARCH = 160;

export function readCommentsLocation(params: Pick<URLSearchParams, "get">): CommentsLocation {
  const contentType = params.get("contentType");
  const reply = params.get("reply");
  const page = Number(params.get("page"));
  const focus = params.get("focus");

  return {
    search: (params.get("search") ?? "").trim().slice(0, MAX_COMMENT_SEARCH),
    contentType: contentType === "Video" || contentType === "Short" ? contentType : undefined,
    status: params.get("status") === "deleted" ? "deleted" : "published",
    reply: reply === "answered" || reply === "unanswered" ? reply : "all",
    sort: params.get("sort") === "old" ? "old" : "new",
    page: Number.isSafeInteger(page) && page > 0 && page <= 1_000_000 ? page : 1,
    focus: focus && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(focus) &&
      focus !== "00000000-0000-0000-0000-000000000000" ? focus : undefined,
  };
}

export function commentsHref(location: CommentsLocation) {
  const params = new URLSearchParams();
  if (location.search) params.set("search", location.search);
  if (location.contentType) params.set("contentType", location.contentType);
  if (location.status !== "published") params.set("status", location.status);
  if (location.reply !== "all") params.set("reply", location.reply);
  if (location.sort !== "new") params.set("sort", location.sort);
  if (location.page > 1) params.set("page", String(location.page));
  if (location.focus) params.set("focus", location.focus);
  return params.size ? `${COMMENTS_PATH}?${params}` : COMMENTS_PATH;
}
