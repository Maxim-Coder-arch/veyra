import { useLocalSearchParams } from "expo-router";
import { useCallback, useEffect, useRef } from "react";
import { ScrollView, View, type ScrollViewInstance } from "react-native";

import { VideoCard } from "@/entities/video";

import { HorizontalSection } from "@/widgets/main-page/collections";
import { CreatorShowcase } from "@/widgets/main-page/creator-showcase";
import { EditorialImage } from "@/widgets/main-page/decor";
import { FeaturedVideo } from "@/widgets/main-page/featured";
import { FeedMarquee } from "@/widgets/main-page/feed-marquee";

import { sizes } from "@/shared/config/theme";

import type { MainPageProps } from "../../model/types";

import { styles } from "../styles/main-page.styles";

export function MainPage({
  artwork,
  creators,
  discoveries,
  featured,
  popular,
  shorts,
}: MainPageProps) {
  const params = useLocalSearchParams<{ section?: string }>();
  const scrollRef = useRef<ScrollViewInstance>(null);
  const offsets = useRef<Record<string, number>>({});
  const pendingSection = useRef<string | null>(null);

  const scrollToSection = useCallback((section: string) => {
    const offset = offsets.current[section];

    if (offset === undefined) {
      pendingSection.current = section;
      return;
    }

    pendingSection.current = null;
    scrollRef.current?.scrollTo({ animated: true, y: offset });
  }, []);

  useEffect(() => {
    if (params.section) {
      scrollToSection(params.section);
      return;
    }

    scrollRef.current?.scrollTo({ animated: true, y: 0 });
  }, [params.section, scrollToSection]);

  const captureSection = useCallback(
    (section: string) => (event: { nativeEvent: { layout: { y: number } } }) => {
      offsets.current[section] = event.nativeEvent.layout.y;

      if (pendingSection.current === section) {
        scrollToSection(section);
      }
    },
    [scrollToSection],
  );

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      ref={scrollRef}
      showsVerticalScrollIndicator={false}
    >
      <FeaturedVideo videos={featured} />

      <View style={styles.collections}>
        <View onLayout={captureSection("popular")}>
          <HorizontalSection
            description="Самые просматриваемые видео недели"
            id="popular"
            title="Сейчас в тренде"
          >
            {popular.map((video) => (
              <View key={video.id} style={{ width: sizes.videoCardWidth }}>
                <VideoCard video={video} />
              </View>
            ))}
          </HorizontalSection>
        </View>

        <EditorialImage src={artwork} />

        <View onLayout={captureSection("creators")}>
          <CreatorShowcase creators={creators} />
        </View>

        <View onLayout={captureSection("shorts")}>
          <HorizontalSection id="shorts" title="Shorts" variant="short">
            {shorts.map((video) => (
              <View key={video.id} style={{ width: sizes.shortCardWidth }}>
                <VideoCard video={video} />
              </View>
            ))}
          </HorizontalSection>
        </View>

        <FeedMarquee />

        <View onLayout={captureSection("discover")}>
          <HorizontalSection
            description="Природа, города и путешествия глазами авторов"
            id="discover"
            title="Мир за кадром"
          >
            {discoveries.map((video) => (
              <View key={video.id} style={{ width: sizes.videoCardWidth }}>
                <VideoCard video={video} />
              </View>
            ))}
          </HorizontalSection>
        </View>
      </View>
    </ScrollView>
  );
}
