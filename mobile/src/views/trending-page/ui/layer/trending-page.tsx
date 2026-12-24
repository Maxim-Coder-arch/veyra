import { useMemo, useState } from "react";

import { ScrollView, Text, View } from "react-native";

import type { TrendingTopicFilter, TrendingVideo } from "@/entities/video";

import { TrendingAuthors } from "@/widgets/trending-page/author-showcase";

import { EditorialFeature } from "@/widgets/trending-page/editorial-feature";

import { TrendingHero } from "@/widgets/trending-page/hero";

import { TrendingToolbar } from "@/widgets/trending-page/toolbar";

import type { TrendingFormat, TrendingSort, } from "@/widgets/trending-page/toolbar";

import { TrendingVideoGrid } from "@/widgets/trending-page/video-grid";

import type { TrendingPageProps } from "../../model/types";

import { styles } from "../styles/trending-page.styles";

const LEAD_LIMIT = 8;
const EDITORIAL_LIMIT = 3;

function sortVideos(videos: readonly TrendingVideo[], sort: TrendingSort) {
  return [...videos].sort((a, b) => {
    if (sort === "title") return a.title.localeCompare(b.title, "ru");
    if (sort === "author") return a.author.name.localeCompare(b.author.name, "ru");

    return b.viewsCount - a.viewsCount;
  });
}

export function TrendingPage({ creators, topics, videos }: TrendingPageProps) {
  const [topic, setTopic] = useState<TrendingTopicFilter>("all");
  const [format, setFormat] = useState<TrendingFormat>("all");
  const [sort, setSort] = useState<TrendingSort>("views");

  const visibleVideos = useMemo(() => {
    const filtered = videos.filter((video) => {
      const matchesTopic = topic === "all" || video.topic === topic;
      const matchesFormat =
        format === "all" ||
        (format === "short" ? video.vertical === true : video.vertical !== true);

      return matchesTopic && matchesFormat;
    });

    return sortVideos(filtered, sort);
  }, [format, sort, topic, videos]);

  const routesCollection = useMemo(
    () =>
      videos
        .filter((video) => video.topic === "travel")
        .slice(0, EDITORIAL_LIMIT),
    [videos],
  );

  const afterglowCollection = useMemo(
    () => videos.filter((video) => video.topic === "afterglow"),
    [videos],
  );

  const leadVideos = visibleVideos.slice(0, LEAD_LIMIT);
  const moreVideos = visibleVideos.slice(LEAD_LIMIT);

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
    >
      <TrendingHero />

      <View style={styles.body}>
        <TrendingToolbar
          format={format}
          onFormatChange={setFormat}
          onSortChange={setSort}
          onTopicChange={setTopic}
          sort={sort}
          topic={topic}
          topics={topics}
        />

        {leadVideos.length > 0 ? (
          <TrendingVideoGrid
            description="Видео, которые чаще всего смотрят и обсуждают на этой неделе."
            id="trending-lead"
            title="Главное за неделю"
            videos={leadVideos}
          />
        ) : (
          <Text style={styles.empty}>
            В выбранной подборке пока нет видео. Попробуйте другую тему или
            формат.
          </Text>
        )}

        <EditorialFeature
          description="Дороги, берега и места, где город остаётся позади."
          eyebrow="Тематическая подборка"
          id="trending-routes"
          image="/media/editorial-lake.webp"
          title="Тихие маршруты"
          videos={routesCollection}
        />

        {moreVideos.length > 0 && (
          <TrendingVideoGrid
            description="Следующая волна: видео, которые быстро набирают просмотры."
            id="trending-more"
            title="Набирают обороты"
            videos={moreVideos}
          />
        )}

        <EditorialFeature
          description="Кадры, снятые в последние минуты дня, когда свет становится мягче, а город — тише."
          eyebrow="После заката"
          id="trending-afterglow"
          image="/media/horizon.webp"
          reverse
          title="Свет, который остаётся"
          videos={afterglowCollection}
        />

        <TrendingAuthors creators={creators} />
      </View>
    </ScrollView>
  );
}
