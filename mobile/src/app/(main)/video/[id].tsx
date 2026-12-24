import { useLocalSearchParams } from "expo-router";

import type { PlaybackSource } from "@/entities/video/model/public-video";
import { NotFoundPage } from "@/views/not-found-page";
import { VideoPage } from "@/views/video-page";

export default function VideoRoute() {
  const { id, source } = useLocalSearchParams<{ id?: string; source?: string }>();
  if (typeof id !== "string" || !/^[\da-f]{8}(-[\da-f]{4}){3}-[\da-f]{12}$/i.test(id)) return <NotFoundPage />;
  const origin: PlaybackSource = source === "Feed" || source === "Channel" || source === "Recommendations" ? source : "Direct";
  return <VideoPage key={id} id={id} source={origin} />;
}
