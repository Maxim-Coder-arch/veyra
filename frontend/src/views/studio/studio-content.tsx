"use client";

import { useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import { ChevronLeft, ChevronRight, CloudUpload, Film, RefreshCw, SearchX } from "lucide-react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useEffect, useState } from "react";

import { categoriesOptions } from "@/entities/category";
import { studioVideosOptions, type StudioVideo, type VideoFilters } from "@/entities/video/studio";
import { DeleteVideoDialog } from "@/features/studio-video/delete-video-dialog";
import { VideoVisibilityDialog } from "@/features/studio-video/video-visibility-dialog";
import { motionDuration } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { Modal } from "@/shared/ui/modal";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";
import { StudioVideoTable } from "@/widgets/studio-video-table";

import { ContentFilters } from "./content/content-filters";
import { CONTENT_PATH, contentEditorHref, contentHref, readContentFilters } from "./content/content-location";
import styles from "./content/studio-content.module.scss";

const statusRefreshMs = 12_000;
const countFormat = new Intl.NumberFormat("ru");
const plurals = new Intl.PluralRules("ru");
const countLabel = { one: "материал", few: "материала", many: "материалов", other: "материала", zero: "материалов", two: "материала" } as const;

type RowAction = { kind: "delete" | "visibility"; video: StudioVideo } | { kind: "copy"; url: string };

export function StudioContent() {
  const reducedMotion = useAppReducedMotion();
  const params = useSearchParams();
  const filters = readContentFilters(params);
  const from = contentHref(filters);
  const userId = useCurrentUser().data?.id ?? "";
  const [action, setAction] = useState<RowAction | null>(null);
  const [notice, setNotice] = useState("");
  const categories = useQuery(categoriesOptions);
  const query = useQuery({
    ...studioVideosOptions(userId, filters),
    refetchInterval: ({ state }) => filters.status === "processing" || filters.status === "uploading" ||
      filters.status === "transcoding" || state.data?.items.some(({ status }) => status === "Uploading" || status === "Processing")
      ? statusRefreshMs : false,
    refetchIntervalInBackground: false,
  });
  const result = query.data;
  const page = result?.page ?? filters.page;

  const resolvedHref = result && page !== filters.page ? contentHref({ ...filters, page }) : null;
  useEffect(() => {
    if (resolvedHref) window.history.replaceState(null, "", resolvedHref);
  }, [resolvedHref]);

  function navigate(next: Partial<VideoFilters>, page = 1) {
    setNotice("");
    const href = contentHref({ ...filters, ...next, page });
    if (href !== from) window.history.pushState(null, "", href);
  }

  function clear() {
    setNotice("");
    if (from !== CONTENT_PATH) window.history.pushState(null, "", CONTENT_PATH);
  }

  async function copy(video: StudioVideo, href: string) {
    const url = new URL(href, window.location.origin).href;
    try {
      await navigator.clipboard.writeText(url);
      setNotice(`Ссылка на «${video.title}» скопирована.`);
    } catch {
      setAction({ kind: "copy", url });
    }
  }

  const filtered = Boolean(filters.search || filters.status || filters.visibility || filters.categoryId || filters.contentType);
  return (
    <div className={workspace.page}>
      <header>
        <div className={workspace.row}>
          <div>
            <h1>Контент</h1>
            <p className={styles.headingMeta}>Видео и Shorts вашего канала</p>
          </div>
          <Link className={`${workspace.primary} ${styles.upload}`} href="/studio/content/upload">
            <CloudUpload aria-hidden="true" /> Загрузить видео
          </Link>
        </div>
      </header>

      <section aria-label="Библиотека канала" className={workspace.panel}>
        <ContentFilters key={filters.search ?? ""} categories={categories.data ?? []}
          categoriesUnavailable={categories.isPending || categories.isError} change={(update) => navigate(update)} clear={clear} filters={filters} />
        {categories.isError && <p className={workspace.muted}>Категории временно недоступны.{" "}
          <button className={styles.clear} type="button" onClick={() => void categories.refetch()}>Повторить</button></p>}
        {notice && <motion.p animate={{ opacity: 1 }} className={workspace.success} initial={reducedMotion ? false : { opacity: 0 }}
          role="status" transition={{ duration: reducedMotion ? 0 : motionDuration.fast }}>{notice}</motion.p>}
        {query.isPending ? (
          <WorkspaceLoading label="Загрузка контента" />
        ) : !result ? (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <div className={`${workspace.row} ${styles.resultHeader}`}>
              <p aria-live="polite"><strong>{countFormat.format(result.totalCount)}</strong> {countLabel[plurals.select(result.totalCount)]}</p>
              <button aria-label="Обновить список" className={workspace.iconButton} disabled={query.isFetching}
                onClick={() => void query.refetch()} title="Обновить список" type="button"><RefreshCw aria-hidden="true" /></button>
            </div>
            {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
            {result.items.length ? (
              <StudioVideoTable categories={categories.data ?? []} editHref={(id) => contentEditorHref(id, from)}
                items={result.items} userId={userId} onCopy={(video, href) => void copy(video, href)}
                onDelete={(video) => { setNotice(""); setAction({ kind: "delete", video }); }}
                onVisibility={(video) => { setNotice(""); setAction({ kind: "visibility", video }); }} />
            ) : (
              <div className={workspace.state}>
                {filtered ? <SearchX aria-hidden="true" /> : <Film aria-hidden="true" />}
                <strong>{filters.search ? "По этому запросу ничего не найдено" : filtered ? "Нет материалов с такими фильтрами" : "На канале пока нет материалов"}</strong>
                {filtered ? <button className={workspace.button} onClick={clear} type="button">Показать все материалы</button> :
                  <Link className={workspace.button} href="/studio/content/upload">Добавить первое видео</Link>}
              </div>
            )}
            {result.totalPages > 1 && <nav aria-label="Страницы контента" className={workspace.row}>
              <p className={workspace.muted}>Страница {page} из {result.totalPages}</p>
              <div className={workspace.actions}>
                <button aria-label="Предыдущая страница" className={workspace.iconButton} disabled={page <= 1}
                  onClick={() => navigate({}, page - 1)} type="button"><ChevronLeft aria-hidden="true" /></button>
                <button aria-label="Следующая страница" className={workspace.iconButton} disabled={page >= result.totalPages}
                  onClick={() => navigate({}, page + 1)} type="button"><ChevronRight aria-hidden="true" /></button>
              </div>
            </nav>}
          </>
        )}
      </section>

      {action?.kind === "delete" && <DeleteVideoDialog key={action.video.id} onClose={() => setAction(null)}
        onDeleted={() => { setAction(null); setNotice("Материал удалён."); }} userId={userId} video={action.video} />}
      {action?.kind === "visibility" && <VideoVisibilityDialog key={action.video.id} onClose={() => setAction(null)}
        onSaved={(video) => { setAction(null); setNotice(!action.video.publishedAt && video.publishedAt
          ? "Материал опубликован." : "Видимость обновлена."); }} userId={userId} video={action.video} />}
      {action?.kind === "copy" && <Modal onClose={() => setAction(null)} open title="Ссылка на материал">
        <label className={workspace.field}>
          Скопируйте ссылку
          <input autoFocus onFocus={(event) => event.target.select()} readOnly value={action.url} />
        </label>
      </Modal>}
    </div>
  );
}
