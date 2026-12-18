import { useQuery } from "@tanstack/react-query";
import { ArrowRight, BarChart3, Clapperboard, Eye, MessageSquare, VideoOff } from "lucide-react";

import { Link } from "@/shared/ui/link";

import { categoriesOptions } from "@/entities/category";
import { channelOptions, statsOptions } from "@/entities/channel";
import { studioVideosOptions } from "@/entities/video/studio";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";
import { StudioChannelCard } from "@/widgets/studio-channel-card";
import { StudioVideoTable } from "@/widgets/studio-video-table";

import styles from "./studio-views.module.scss";

const statsItems = [
  { key: "videosCount", label: "Видео", icon: Clapperboard },
  { key: "totalViews", label: "Всего просмотров", icon: Eye },
  { key: "commentsCount", label: "Комментарии", icon: MessageSquare },
  { key: "averageViews", label: "Просмотров на видео", icon: BarChart3 },
] as const;

const format = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 2 });

export const StudioOverview = () => {
  const userId = useCurrentUser().data?.id ?? "";
  const channel = useQuery(channelOptions(userId));
  const stats = useQuery(statsOptions(userId));
  const videos = useQuery(studioVideosOptions(userId, { page: 1, pageSize: 5, sort: "date_desc" }));
  const categories = useQuery(categoriesOptions);

  return (
    <div className={workspace.page}>
      <header>
        <h1>Обзор канала</h1>
        <p className={workspace.muted}>Статистика, оформление и последние публикации.</p>
      </header>

      {channel.isPending ? (
        <WorkspaceLoading label="Загрузка канала" rows={2} />
      ) : channel.isError ? (
        <WorkspaceError error={channel.error} onRetry={() => void channel.refetch()} />
      ) : (
        <StudioChannelCard channel={channel.data} />
      )}

      <section aria-labelledby="studio-stats" className={styles.section}>
        <h2 id="studio-stats">Статистика</h2>
        {stats.isPending ? (
          <WorkspaceLoading label="Загрузка статистики" rows={1} />
        ) : stats.isError ? (
          <WorkspaceError error={stats.error} onRetry={() => void stats.refetch()} />
        ) : (
          <dl className={styles.stats}>
            {statsItems.map(({ key, label, icon: Icon }) => (
              <div className={styles.stat} key={key}>
                <dt>
                  <Icon aria-hidden="true" />
                  {label}
                </dt>
                <dd>{format.format(stats.data[key])}</dd>
              </div>
            ))}
          </dl>
        )}
      </section>

      <section aria-labelledby="studio-recent" className={workspace.panel}>
        <div className={workspace.row}>
          <h2 id="studio-recent">Последние видео</h2>
          <Link className={workspace.button} href="/studio/content">
            Весь контент <ArrowRight aria-hidden="true" />
          </Link>
        </div>

        {videos.isPending ? (
          <WorkspaceLoading label="Загрузка видео" />
        ) : videos.isError ? (
          <WorkspaceError error={videos.error} onRetry={() => void videos.refetch()} />
        ) : videos.data.items.length ? (
          <>
            {categories.isError && (
              <WorkspaceError error={categories.error} onRetry={() => void categories.refetch()} />
            )}
            <StudioVideoTable categories={categories.data ?? []} items={videos.data.items} />
          </>
        ) : (
          <div className={workspace.state}>
            <VideoOff aria-hidden="true" />
            <strong>На канале пока нет видео</strong>
            <p className={workspace.muted}>Здесь появятся последние публикации канала.</p>
          </div>
        )}
      </section>
    </div>
  );
};
