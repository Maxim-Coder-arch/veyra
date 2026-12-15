import { useLocalSearchParams } from "expo-router";

import { getVideoById } from "@/mocks/feed";
import { NotFoundPage } from "@/views/not-found-page";
import { VideoPage } from "@/views/video-page";

export default function VideoRoute() {
  const params = useLocalSearchParams<{ id?: string }>();
  const video = params.id ? getVideoById(params.id) : undefined;

  if (!video) {
    return <NotFoundPage />;
  }

  return <VideoPage video={video} />;
}
