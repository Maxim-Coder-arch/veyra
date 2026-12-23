import type { VideoFilters } from "@/entities/video/studio";

export const CONTENT_PATH = "/studio/content";
export const CONTENT_PAGE_SIZE = 12;

export const contentTypes = [
  { value: "Video", label: "Видео" },
  { value: "Short", label: "Shorts" },
] as const;

export const statuses = [
  { value: "uploading", label: "Загружаются" },
  { value: "transcoding", label: "Обрабатываются" },
  { value: "processing", label: "Загрузка и обработка" },
  { value: "failed", label: "С ошибками" },
  { value: "unpublished", label: "Не опубликованы" },
  { value: "published", label: "Опубликованы" },
] as const;

export const visibilities = [
  { value: "Public", label: "Публичное" },
  { value: "Unlisted", label: "По ссылке" },
  { value: "Private", label: "Приватное" },
] as const;

export const sorts = [
  { value: "date_desc", label: "Новые добавления" },
  { value: "date_asc", label: "Старые добавления" },
  { value: "published_desc", label: "Сначала новые публикации" },
  { value: "published_asc", label: "Сначала ранние публикации" },
  { value: "views_desc", label: "Больше просмотров" },
] as const;

export function readContentFilters(params: Pick<URLSearchParams, "get">): VideoFilters {
  const page = Number(params.get("page"));
  const categoryId = params.get("categoryId");
  return {
    page: Number.isSafeInteger(page) && page > 0 && page <= 100_000 ? page : 1,
    pageSize: CONTENT_PAGE_SIZE,
    search: params.get("search")?.trim().slice(0, 200) || undefined,
    sort: sorts.find(({ value }) => params.get("sort") === value)?.value ?? "date_desc",
    status: statuses.find(({ value }) => params.get("status") === value)?.value,
    visibility: visibilities.find(({ value }) => params.get("visibility") === value)?.value,
    contentType: contentTypes.find(({ value }) => params.get("contentType") === value)?.value,
    categoryId: categoryId && /^[\da-f]{8}(-[\da-f]{4}){3}-[\da-f]{12}$/i.test(categoryId) &&
      categoryId !== "00000000-0000-0000-0000-000000000000" ? categoryId : undefined,
  };
}

export function contentHref(filters: VideoFilters) {
  const params = new URLSearchParams();
  if (filters.page > 1) params.set("page", String(filters.page));
  if (filters.search) params.set("search", filters.search);
  if (filters.sort !== "date_desc") params.set("sort", filters.sort);
  if (filters.status) params.set("status", filters.status);
  if (filters.visibility) params.set("visibility", filters.visibility);
  if (filters.contentType) params.set("contentType", filters.contentType);
  if (filters.categoryId) params.set("categoryId", filters.categoryId);
  return params.size ? `${CONTENT_PATH}?${params}` : CONTENT_PATH;
}

export function contentEditorHref(id: string, from?: string) {
  const href = `${CONTENT_PATH}/${encodeURIComponent(id)}`;
  return from && from !== CONTENT_PATH ? `${href}?${new URLSearchParams({ from })}` : href;
}

export function contentReturnHref(value: string | null) {
  if (!value?.startsWith(`${CONTENT_PATH}?`)) return CONTENT_PATH;
  return contentHref(readContentFilters(new URLSearchParams(value.slice(CONTENT_PATH.length + 1))));
}
