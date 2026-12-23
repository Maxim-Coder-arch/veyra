"use client";

import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowUpRight, ChevronDown, CornerDownRight, Film, MessageCircle, Smartphone, Trash2, UserRound } from "lucide-react";
import Link from "next/link";
import { useId, useRef, useState } from "react";

import { timestamp } from "@/entities/studio/analytics-format";
import { removeStudioComment, replyToStudioComment, studioCommentKeys, studioRepliesOptions, type StudioComment } from "@/entities/studio/comments";
import { CommentTextForm } from "@/features/video-comments/comment-text-form";
import { useCommentAction } from "@/features/video-comments/use-comment-action";
import { ApiError } from "@/shared/api/http";
import { VIDEO_COMMENTS_ID } from "@/shared/config/navigation";
import { Modal } from "@/shared/ui/modal";
import { getErrorMessage, WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import styles from "./comments.module.scss";

type CommentContext = Pick<StudioComment, "videoId" | "videoTitle" | "contentType">;
type DiscussionComment = Omit<StudioComment, keyof CommentContext | "hasOwnerReply"> & { hasOwnerReply?: boolean };

interface ThreadProps {
  userId: string;
  context: CommentContext;
  onFocus: (id: string) => void;
  onNotice: (message: string) => void;
  retainReplyContext: boolean;
}

const PREVIEW_LENGTH = 360;

function actionError(error: unknown) {
  if (error instanceof ApiError && error.status === 404) return "Комментарий больше недоступен. Обновите список.";
  if (error instanceof ApiError && error.status === 409) return "Комментарий изменился. Обновите список перед повтором.";
  return getErrorMessage(error);
}

export function CommentRow({ comment, focused = false, depth = 0, ...thread }: ThreadProps & {
  comment: DiscussionComment;
  focused?: boolean;
  depth?: number;
}) {
  const { userId, context, onFocus, onNotice, retainReplyContext } = thread;
  const client = useQueryClient();
  const branchId = useId();
  const deleting = useRef(false);
  const [composer, setComposer] = useState(false);
  const [expanded, setExpanded] = useState(focused && comment.repliesCount > 0);
  const [fullText, setFullText] = useState(false);
  const [confirm, setConfirm] = useState(false);
  const name = comment.authorName || "Зритель";
  const parentId = comment.parentCommentId;
  const typeLabel = context.contentType === "Short" ? "Shorts" : "Видео";
  const TypeIcon = context.contentType === "Short" ? Smartphone : Film;
  const publicationHref = `/${context.contentType === "Short" ? "shorts" : "video"}/${context.videoId}#${VIDEO_COMMENTS_ID}`;

  function refreshStudio() {
    return Promise.all([
      client.invalidateQueries({ queryKey: studioCommentKeys.lists(userId) }),
      client.invalidateQueries({ queryKey: studioCommentKeys.threads(userId, context.videoId) }),
    ]);
  }

  const reply = useCommentAction(context.videoId, userId, (text: string) => replyToStudioComment(comment.id, text), true);
  const remove = useCommentAction(context.videoId, userId, () => removeStudioComment(comment.id), true);

  async function sendReply(text: string) {
    await reply.mutateAsync(text);
    if (retainReplyContext) onFocus(comment.id);
    await refreshStudio();
  }

  async function deleteComment() {
    if (deleting.current) return;
    deleting.current = true;
    try {
      await remove.mutateAsync(undefined);
      setConfirm(false);
      onNotice("Комментарий удалён. Ветка ответов сохранена.");
      await refreshStudio();
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        setConfirm(false);
        onNotice("Комментарий больше недоступен. Список обновлён.");
        await refreshStudio();
      }
    } finally {
      deleting.current = false;
    }
  }

  const truncated = !fullText && comment.text.length > PREVIEW_LENGTH;

  return (
    <li className={styles.row} data-focus={focused || undefined} data-nested={depth > 0 || undefined}>
      <article className={styles.comment} aria-label={comment.isDeleted ? "Удалённый комментарий" : `Комментарий от ${name}`}>
        <span aria-hidden="true" className={styles.avatar}>
          <UserRound />
          {!comment.isDeleted && comment.authorAvatarUrl &&
            <img key={comment.authorAvatarUrl} alt="" loading="lazy" src={comment.authorAvatarUrl}
              onError={(event) => { event.currentTarget.hidden = true; }} />}
        </span>
        <div className={styles.body}>
          <header className={styles.identity}>
            <strong>{comment.isDeleted ? "Комментарий удалён" : name}</strong>
            <time dateTime={comment.createdAt}>{timestamp.format(new Date(comment.createdAt))} UTC</time>
            {!comment.isDeleted && comment.authorId === userId && <span className={styles.tag}>Вы</span>}
            {parentId && <span className={styles.tag}><CornerDownRight aria-hidden="true" /> Ответ</span>}
          </header>
          {depth === 0 && <div className={styles.context}>
            <Link href={publicationHref}><TypeIcon aria-hidden="true" /><span>{typeLabel} · {context.videoTitle}</span><ArrowUpRight aria-hidden="true" /></Link>
            {parentId && <button type="button" onClick={() => onFocus(parentId)}>Исходный комментарий</button>}
          </div>}
          {!comment.isDeleted && <>
            <p className={styles.text}>{truncated ? `${comment.text.slice(0, PREVIEW_LENGTH)}…` : comment.text}</p>
            {comment.text.length > PREVIEW_LENGTH && <button className={styles.textButton} type="button" onClick={() => setFullText(!fullText)}>
              {fullText ? "Свернуть текст" : "Развернуть текст"}
            </button>}
          </>}
          <div className={styles.actions}>
            {!comment.isDeleted && <>
              <button type="button" aria-expanded={composer} onClick={() => setComposer(!composer)} disabled={reply.isPending}>
                <MessageCircle aria-hidden="true" /> Ответить
              </button>
              <button type="button" onClick={() => { remove.reset(); setConfirm(true); }}><Trash2 aria-hidden="true" /> Удалить</button>
            </>}
            <button type="button" aria-expanded={expanded} aria-controls={expanded ? branchId : undefined} onClick={() => setExpanded(!expanded)}>
              <ChevronDown aria-hidden="true" /> {expanded ? "Свернуть ветку" : comment.repliesCount ? `Ответы: ${comment.repliesCount}` : "Открыть ветку"}
            </button>
            {comment.hasOwnerReply && <span className={styles.answered}>Есть ответ автора</span>}
          </div>
          {composer && <CommentTextForm label={`Ответ для ${name}`} classes={{
            composer: styles.composer, error: styles.error, actions: styles.actions, primary: styles.primary,
          }}
            pending={reply.isPending} error={reply.isError ? actionError(reply.error) : undefined}
            onSave={sendReply} onDone={() => {
              setComposer(false);
              setExpanded(true);
              onNotice("Ответ опубликован.");
            }} onCancel={() => { reply.reset(); setComposer(false); }} />}
        </div>
      </article>
      {expanded && <div className={styles.branch} data-indent={depth < 2 || undefined} id={branchId}>
        <RepliesList parentId={comment.id} depth={depth + 1} {...thread} />
      </div>}
      {confirm && <Modal closeDisabled={remove.isPending} onClose={() => setConfirm(false)} open title="Удалить комментарий?">
        <p>Текст исчезнет из обсуждения. Ответы останутся.</p>
        {remove.isError && <p className={styles.error} role="alert">{actionError(remove.error)}</p>}
        <div className={styles.actions}>
          <button className={styles.danger} disabled={remove.isPending} onClick={() => void deleteComment()} type="button">
            {remove.isPending ? "Удаляем…" : "Удалить комментарий"}
          </button>
          <button disabled={remove.isPending} onClick={() => setConfirm(false)} type="button">Отмена</button>
        </div>
      </Modal>}
    </li>
  );
}

function RepliesList({ parentId, depth, ...thread }: ThreadProps & { parentId: string; depth: number }) {
  const query = useInfiniteQuery(studioRepliesOptions(thread.userId, thread.context.videoId, parentId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка ответов" rows={1} />;

  const items = new Map(query.data?.pages.flatMap((page) => page.items).map((comment) => [comment.id, comment]));

  return (
    <>
      {items.size > 0 && <ul aria-label="Ответы" className={styles.replyList}>
        {Array.from(items.values(), (comment) =>
          <CommentRow key={comment.id} comment={comment} depth={depth} {...thread} />)}
      </ul>}
      {query.isError ? <WorkspaceError error={query.error} onRetry={() => void (
        query.isFetchNextPageError ? query.fetchNextPage({ cancelRefetch: false }) : query.refetch()
      )} /> : items.size === 0 && <p className={styles.note}>В ветке пока нет ответов.</p>}
      {query.hasNextPage && !query.isError && <button className={styles.textButton} disabled={query.isFetching} type="button"
        onClick={() => void query.fetchNextPage({ cancelRefetch: false })}>
        {query.isFetchingNextPage ? "Загрузка…" : "Ещё ответы"}
      </button>}
    </>
  );
}
