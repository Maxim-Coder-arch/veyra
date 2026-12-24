import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ChevronDown, ChevronUp } from "lucide-react-native";
import { useRef, useState } from "react";
import { Pressable, Text, TextInput, View } from "react-native";

import { commentKey, commentOptions, publishComment, type VideoComment } from "@/entities/comment";
import { publicVideoKeys } from "@/entities/video/api/keys";
import { formatDate } from "@/entities/video/model/presentation";
import { colors, sizes } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { getErrorMessage, WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { styles } from "./styles";

interface DiscussionProps {
  video: string;
  viewer: string | null;
}

export function WatchComments({ video, viewer, count }: DiscussionProps & { count: number }) {
  const [open, setOpen] = useState(false);
  const router = useRouter();
  const Chevron = open ? ChevronUp : ChevronDown;
  return <View style={styles.section}>
    <Pressable accessibilityRole="button" accessibilityState={{ expanded: open }} style={styles.button} onPress={() => setOpen(!open)}>
      <Text style={styles.heading}>Комментарии · {count}</Text>
      <Chevron color={colors.textSecondary} size={sizes.iconMd} />
    </Pressable>
    {open && <>
      {viewer ? <Composer video={video} viewer={viewer} parent={null} /> :
        <Pressable accessibilityRole="link" style={styles.button} onPress={() => router.push("/auth/login")}>
          <Text style={styles.action}>Войти, чтобы оставить комментарий</Text>
        </Pressable>}
      <Thread video={video} viewer={viewer} parent={null} depth={0} />
    </>}
  </View>;
}

function Composer({ video, viewer, parent, onSent }: { video: string; viewer: string; parent: string | null; onSent?: () => void }) {
  const [draft, setDraft] = useState("");
  const locked = useRef(false);
  const client = useQueryClient();
  const mutation = useMutation({
    mutationFn: (text: string) => publishComment(video, parent, text),
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: commentKey(viewer, video) }),
        client.invalidateQueries({ queryKey: publicVideoKeys.watch(viewer, video), exact: true }),
      ]);
    },
  });
  async function send() {
    const text = draft.trim();
    if (!text || locked.current) return;
    locked.current = true;
    try {
      await mutation.mutateAsync(text);
      setDraft("");
      onSent?.();
    } catch {
      // Preserve the draft for retry.
    } finally {
      locked.current = false;
    }
  }

  return <View style={styles.form}>
    <TextInput accessible accessibilityLabel={parent ? "Текст ответа" : "Текст комментария"}
      multiline maxLength={2000} value={draft} editable={!mutation.isPending} style={styles.input}
      placeholder={parent ? "Напишите ответ" : "Оставьте комментарий"} placeholderTextColor={colors.textSecondary} onChangeText={setDraft} />
    {mutation.isError && <Text accessibilityRole="alert" style={styles.error}>{getErrorMessage(mutation.error)}</Text>}
    <Pressable accessibilityRole="button" style={styles.button} disabled={!draft.trim() || mutation.isPending} onPress={() => void send()}>
      <Text style={styles.action}>{mutation.isPending ? "Отправляем…" : "Отправить"}</Text>
    </Pressable>
  </View>;
}

function Thread({ parent, depth, ...props }: DiscussionProps & { parent: string | null; depth: number }) {
  const query = useInfiniteQuery(commentOptions(props.viewer, props.video, parent));
  if (query.isPending) return <WorkspaceLoading label="Загрузка комментариев" rows={1} />;
  const items = new Map(query.data?.pages.flatMap(({ items }) => items).map((comment) => [comment.id, comment]));
  return <View style={[styles.section, depth > 0 && depth <= 2 && styles.branch]}>
    {Array.from(items.values(), (comment) =>
      <CommentRow key={comment.id} comment={comment} depth={depth} {...props} />)}
    {query.isError ? <WorkspaceError error={query.error} onRetry={() => void (query.isFetchNextPageError
      ? query.fetchNextPage({ cancelRefetch: false }) : query.refetch())} />
      : items.size === 0 && <Text style={styles.body}>{parent ? "Ответов пока нет." : "Комментариев пока нет."}</Text>}
    {query.hasNextPage && !query.isError && <Pressable accessibilityRole="button" disabled={query.isFetching} style={styles.button}
      onPress={() => void query.fetchNextPage({ cancelRefetch: false })}>
      <Text style={styles.action}>{query.isFetchingNextPage ? "Загрузка…" : parent ? "Ещё ответы" : "Ещё комментарии"}</Text>
    </Pressable>}
  </View>;
}

function CommentRow({ comment, depth, video, viewer }: DiscussionProps & { comment: VideoComment; depth: number }) {
  const [reply, setReply] = useState(false);
  const [branch, setBranch] = useState(false);
  return <View style={styles.comment}>
    <View style={styles.row}>
      <Image source={comment.isDeleted ? null : getMediaSource(comment.authorAvatarUrl)} style={styles.avatar} />
      <View style={styles.text}>
        <Text style={styles.action}>{comment.isDeleted ? "Комментарий удалён" : comment.authorName || "Зритель"}</Text>
        <Text style={styles.meta}>{formatDate.format(new Date(comment.createdAt))}</Text>
        {!comment.isDeleted && <Text style={styles.body}>{comment.text}</Text>}
      </View>
    </View>
    <View style={styles.actions}>
      {!comment.isDeleted && viewer && <Pressable accessibilityRole="button" accessibilityState={{ expanded: reply }}
        style={styles.button} onPress={() => setReply(!reply)}><Text style={styles.action}>{reply ? "Отмена" : "Ответить"}</Text></Pressable>}
      {(comment.repliesCount > 0 || comment.isDeleted || branch) && <Pressable accessibilityRole="button" style={styles.button}
        accessibilityState={{ expanded: branch }} onPress={() => setBranch(!branch)}>
        <Text style={styles.action}>{branch ? "Свернуть ответы" : comment.repliesCount ? `Ответы · ${comment.repliesCount}` : "Открыть ветку"}</Text>
      </Pressable>}
    </View>
    {reply && viewer && <Composer video={video} viewer={viewer} parent={comment.id}
      onSent={() => { setReply(false); setBranch(true); }} />}
    {branch && <Thread video={video} viewer={viewer} parent={comment.id} depth={depth + 1} />}
  </View>;
}
