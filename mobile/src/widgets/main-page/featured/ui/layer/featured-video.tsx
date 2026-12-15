import { FlatList, useWindowDimensions, View } from "react-native";

import type { FeaturedVideoData } from "@/entities/video";

import { useFeaturedVideo } from "../../hooks/use-featured-video";

import type { FeaturedVideoProps } from "../../model/types";

import { FeaturedSlide } from "./components/featured-slide";
import { FeaturedVideoControls } from "./components/featured-video-controls";

import { styles } from "../styles/featured-video.styles";

export function FeaturedVideo({ videos }: FeaturedVideoProps) {
  const { width } = useWindowDimensions();
  const { listRef, selectedIndex, move, select, handleScrollEnd } =
    useFeaturedVideo(videos, width);

  if (!videos.length) return null;

  return (
    <View style={styles.hero}>
      <FlatList
        data={videos}
        getItemLayout={(_, index) => ({
          length: width,
          offset: width * index,
          index,
        })}
        horizontal
        keyExtractor={(item) => item.id}
        onMomentumScrollEnd={(event) =>
          handleScrollEnd(event.nativeEvent.contentOffset.x)
        }
        pagingEnabled
        ref={listRef}
        renderItem={({ item }) => <FeaturedSlide video={item} width={width} />}
        showsHorizontalScrollIndicator={false}
      />

      <FeaturedVideoControls
        onMove={move}
        onSelect={select}
        selectedIndex={selectedIndex}
        videos={videos as readonly FeaturedVideoData[]}
      />
    </View>
  );
}
