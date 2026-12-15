import { useLocalSearchParams } from "expo-router";

import { getCreatorVideos, mockFeed } from "@/mocks/feed";
import { CreatorPage } from "@/views/creator-page";
import { NotFoundPage } from "@/views/not-found-page";

export default function CreatorRoute() {
  const params = useLocalSearchParams<{ id?: string }>();
  const creator = mockFeed.creators.find((item) => item.id === params.id);

  if (!creator) {
    return <NotFoundPage />;
  }

  return (
    <CreatorPage
      creator={creator}
      videos={getCreatorVideos(creator.id)}
    />
  );
}
