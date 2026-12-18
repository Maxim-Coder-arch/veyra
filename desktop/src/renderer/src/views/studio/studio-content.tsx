import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight, CloudUpload, Film } from "lucide-react";
import { useEffect, useState } from "react";

import { Link } from "@/shared/ui/link";

import { categoriesOptions } from "@/entities/category";
import { studioVideosOptions, type StudioVideo, type VideoOrder } from "@/entities/video/studio";
import { DeleteVideoDialog } from "@/features/studio-video/delete-video-dialog";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";
import { StudioVideoTable } from "@/widgets/studio-video-table";

import styles from "./studio-views.module.scss";

const PAGE_SIZE = 12;

export const StudioContent = () => {
  const userId = useCurrentUser().data?.id ?? "";
  const [sort, setSort] = useState<VideoOrder>("date_desc");
  const [categoryId, setCategoryId] = useState("");
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<StudioVideo | null>(null);
  const [notice, setNotice] = useState("");
  const categories = useQuery(categoriesOptions);
  const query = useQuery({
    ...studioVideosOptions(userId, { page, pageSize: PAGE_SIZE, sort, categoryId: categoryId || undefined }),
    placeholderData: keepPreviousData,
  });
  const result = query.data;
  const totalPages = Math.max(1, result?.totalPages ?? 1);
  const needsCorrection = Boolean(result && !query.isPlaceholderData && page > totalPages);
  const keyword = search.trim().toLocaleLowerCase("ru");
  const visible = result?.items.filter((video) => video.title.toLocaleLowerCase("ru").includes(keyword)) ?? [];
  const isUpdating = query.isPlaceholderData || needsCorrection;

  useEffect(() => {
    if (needsCorrection) setPage(totalPages);
  }, [needsCorrection, totalPages]);

  return (
    <div className={workspace.page}>
      <header>
        <div className={workspace.row}>
          <div>
            <h1>Контент</h1>
            <p className={workspace.muted}>Управляйте видео и черновиками канала.</p>
          </div>
          <Link className={workspace.primary} href="/studio/content/upload"><CloudUpload aria-hidden="true" /> Загрузить видео</Link>
        </div>
      </header>

      <section aria-label="Видео и фильтры" className={workspace.panel}>
        <div className={styles.filters}>
          <div className={workspace.field}>
            <label htmlFor="studio-search">Поиск на текущей странице</label>
            <input
              id="studio-search"
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Название видео"
              type="search"
              value={search}
            />
          </div>
          <div className={workspace.field}>
            <label htmlFor="studio-category">Категория</label>
            <select
              disabled={categories.isPending || categories.isError}
              id="studio-category"
              onChange={(event) => {
                setCategoryId(event.target.value);
                setPage(1);
              }}
              value={categoryId}
            >
              <option value="">Все категории</option>
              {categories.data?.map(({ id, name }) => (
                <option key={id} value={id}>
                  {name}
                </option>
              ))}
            </select>
          </div>
          <div className={workspace.field}>
            <label htmlFor="studio-sort">Сортировка</label>
            <select
              id="studio-sort"
              onChange={(event) => {
                setSort(event.target.value === "date_asc" ? "date_asc" : "date_desc");
                setPage(1);
              }}
              value={sort}
            >
              <option value="date_desc">Сначала новые</option>
              <option value="date_asc">Сначала старые</option>
            </select>
          </div>
        </div>

        {categories.isError && <WorkspaceError error={categories.error} onRetry={() => void categories.refetch()} />}
        {notice && (
          <p className={workspace.success} role="status">
            {notice}
          </p>
        )}
        {query.isPending || isUpdating ? (
          <WorkspaceLoading label="Загрузка видео" />
        ) : query.isError ? (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : visible.length ? (
          <StudioVideoTable
            categories={categories.data ?? []}
            items={visible}
            onDelete={(video) => {
              setNotice("");
              setSelected(video);
            }}
          />
        ) : (
          <div className={workspace.state}>
            <Film aria-hidden="true" />
            <strong>
              {keyword
                ? "На этой странице ничего не найдено"
                : categoryId
                  ? "В этой категории нет видео"
                  : "На канале пока нет видео"}
            </strong>
            {keyword && (
              <button className={workspace.button} onClick={() => setSearch("")} type="button">
                Очистить поиск
              </button>
            )}
            {!keyword && categoryId && (
              <button
                className={workspace.button}
                onClick={() => {
                  setCategoryId("");
                  setPage(1);
                }}
                type="button"
              >
                Все категории
              </button>
            )}
          </div>
        )}

        {result && !query.isError && (
          <div aria-label="Страницы списка" className={workspace.row}>
            <p aria-live="polite" className={workspace.muted}>
              Страница {Math.min(page, totalPages)} из {totalPages} · Видео: {result.totalCount}
            </p>
            <div className={workspace.actions}>
              <button
                aria-label="Предыдущая страница"
                className={workspace.iconButton}
                disabled={page <= 1 || isUpdating}
                onClick={() => setPage(page - 1)}
                type="button"
              >
                <ChevronLeft aria-hidden="true" />
              </button>
              <button
                aria-label="Следующая страница"
                className={workspace.iconButton}
                disabled={page >= totalPages || isUpdating}
                onClick={() => setPage(page + 1)}
                type="button"
              >
                <ChevronRight aria-hidden="true" />
              </button>
            </div>
          </div>
        )}
      </section>

      {selected && (
        <DeleteVideoDialog
          key={selected.id}
          onClose={() => setSelected(null)}
          onDeleted={() => {
            setSelected(null);
            setNotice("Видео удалено.");
          }}
          userId={userId}
          video={selected}
        />
      )}
    </div>
  );
};
