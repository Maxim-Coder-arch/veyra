"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { ChevronDown, ChevronUp, UserRound } from "lucide-react";
import { useId, useState } from "react";

import { commentsOptions, createComment, deleteComment, editComment, setCommentReaction, type CommentSort, type VideoComment } from "@/entities/comment";
import { useCommentAction } from "@/features/video-comments/use-comment-action";
import { isChannelId } from "@/shared/config/navigation";
import { ChannelLink } from "@/shared/ui/channel-link";
import { Modal } from "@/shared/ui/modal";
import { ReactionButtons } from "@/shared/ui/reaction-buttons";
import { Skeleton } from "@/shared/ui/skeleton";

import { CommentComposer } from "./comment-composer";
import styles from "./watch-comments.module.scss";

const date = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });

interface ThreadProps {
  videoId: string;
  viewerId: string | null;
  sort: CommentSort;
}

function authorName(comment: VideoComment) {
  return comment.isDeleted ? "удалённый комментарий" : comment.authorName.trim() || "Пользователь";
}

export function CommentList({ parent, ...thread }: ThreadProps & { parent?: VideoComment }) {
  const query = useInfiniteQuery(commentsOptions(thread.videoId, thread.viewerId, parent?.id ?? null, thread.sort));

  if (query.isPending) return <div aria-label="Загрузка комментариев" role="status"><Skeleton className={styles.skeleton} /></div>;

  const unique = new Map(query.data?.pages.flatMap((page) => page.items).map((comment) => [comment.id, comment]));
  const comments = Array.from(unique.values());

  return (
    <>
      {comments.length > 0 && (
        <ul className={styles.list}>
          {comments.map((comment) => <CommentItem key={comment.id} comment={comment} parent={parent} {...thread} />)}
        </ul>
      )}
      {query.isError ? (
        <div className={styles.status} role="alert">
          <span>{comments.length ? "Не удалось загрузить ещё комментарии." : "Не удалось загрузить комментарии."}</span>
          <button type="button" onClick={() => {
            if (query.isFetchNextPageError) void query.fetchNextPage({ cancelRefetch: false });
            else void query.refetch();
          }}>Повторить</button>
        </div>
      ) : comments.length === 0 && <p className={styles.hint}>{parent ? "Ответов пока нет." : "Комментариев пока нет."}</p>}
      {query.hasNextPage && !query.isError && (
        <button className={styles.more} disabled={query.isFetching} type="button"
          onClick={() => void query.fetchNextPage({ cancelRefetch: false })}>
          {query.isFetchingNextPage ? "Загрузка…" : parent ? "Ещё ответы" : "Ещё комментарии"}
        </button>
      )}
    </>
  );
}

function CommentItem({ comment, parent, ...thread }: ThreadProps & { comment: VideoComment; parent?: VideoComment }) {
  const { videoId, viewerId } = thread;
  const [expanded, setExpanded] = useState(false);
  const [editor, setEditor] = useState<"reply" | "edit" | null>(null);
  const [confirm, setConfirm] = useState(false);
  const branchId = useId();
  const owner = viewerId === comment.authorId;
  const reaction = useCommentAction(videoId, viewerId, (value: boolean | null) => setCommentReaction(comment.id, value));
  const removal = useCommentAction(videoId, viewerId, () => deleteComment(comment.id), true);
  const name = authorName(comment);

  return (
    <li className={styles.item} id={`comment-${comment.id}`}>
      <article className={styles.comment}>
        <span aria-hidden="true" className={styles.avatar}>
          <UserRound aria-hidden="true" />
          {!comment.isDeleted && comment.authorAvatarUrl &&
            <img alt="" key={comment.authorAvatarUrl} loading="lazy"
              onError={(event) => { event.currentTarget.hidden = true; }} src={comment.authorAvatarUrl} />}
        </span>
        <div className={styles.body}>
          <header className={styles.identity}>
            <strong>{comment.isDeleted ? "Комментарий удалён" : name}</strong>
            <time dateTime={comment.createdAt}>{date.format(new Date(comment.createdAt))}</time>
            {!comment.isDeleted && comment.isVideoAuthor && <span>Автор видео</span>}
            {!comment.isDeleted && comment.updatedAt && <span>изменён</span>}
          </header>
          {parent && <a className={styles.context} href={`#comment-${parent.id}`}>В ответ на: {authorName(parent)}</a>}
          {!comment.isDeleted && (
            <>
              {editor === "edit" && viewerId ? (
                <CommentComposer videoId={videoId} viewerId={viewerId} label="Редактировать комментарий"
                  initial={comment.text} saveLabel="Сохранить" onSave={(text) => editComment(comment.id, text)}
                  onDone={() => setEditor(null)} onCancel={() => setEditor(null)} />
              ) : <p className={styles.text}>{comment.text}</p>}
              <div className={styles.actions}>
                <ReactionButtons current={comment.currentUserReaction} likes={comment.likesCount} dislikes={comment.dislikesCount}
                  disabled={!viewerId || reaction.isPending}
                  onChoose={(choice) => reaction.mutate(comment.currentUserReaction === choice ? null : choice)} />
                {viewerId && <button onClick={() => setEditor("reply")} type="button">Ответить</button>}
                {isChannelId(comment.authorChannelId) && (
                  <ChannelLink channelId={comment.authorChannelId} className={styles.channelLink}
                    label={comment.authorChannelName ? `Открыть канал «${comment.authorChannelName}»` : undefined}>Канал автора</ChannelLink>
                )}
                {owner && <>
                  <button onClick={() => setEditor("edit")} type="button">Редактировать</button>
                  <button onClick={() => setConfirm(true)} type="button">Удалить</button>
                </>}
              </div>
              {reaction.isError && <p className={styles.error} role="alert">Не удалось обновить реакцию.</p>}
              {editor === "reply" && viewerId && (
                <CommentComposer videoId={videoId} viewerId={viewerId} label={`Ответ для ${name}`}
                  onSave={(text) => createComment(videoId, comment.id, text)}
                  onDone={() => { setEditor(null); setExpanded(true); }} onCancel={() => setEditor(null)} />
              )}
            </>
          )}
          <button aria-controls={expanded ? branchId : undefined} aria-expanded={expanded} className={styles.branchToggle}
            onClick={() => setExpanded(!expanded)} type="button">
            {expanded ? <ChevronUp aria-hidden="true" /> : <ChevronDown aria-hidden="true" />}
            {expanded ? "Свернуть ответы" : comment.repliesCount > 0 ? `Ответы: ${comment.repliesCount}` : "Показать ветку"}
          </button>
        </div>
      </article>
      {expanded && <div className={styles.branch} data-indented={comment.depth < 2} id={branchId}>
        <CommentList parent={comment} {...thread} />
      </div>}
      {confirm && <Modal onClose={() => { if (!removal.isPending) setConfirm(false); }} open title="Удалить комментарий?">
        <p>Ответы останутся в обсуждении.</p>
        {removal.isError && <p className={styles.error} role="alert">Не удалось удалить комментарий.</p>}
        <div className={styles.actions}>
          <button className={styles.primary} disabled={removal.isPending}
            onClick={() => removal.mutate(undefined, { onSuccess: () => setConfirm(false) })} type="button">
            {removal.isPending ? "Удаляем…" : "Удалить комментарий"}
          </button>
          <button disabled={removal.isPending} onClick={() => setConfirm(false)} type="button">Отмена</button>
        </div>
      </Modal>}
    </li>
  );
}
