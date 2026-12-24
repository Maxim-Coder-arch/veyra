import { useLocalSearchParams } from "expo-router";

import { getCreatorVideos, mockFeed } from "@/mocks/feed";
import { PublicCreatorPage } from "@/views/creator-page/ui/layer/public-creator-page";
import { CreatorPage } from "@/views/creator-page";
import { NotFoundPage } from "@/views/not-found-page";

export default function CreatorRoute() {
  const params = useLocalSearchParams<{ id?: string }>();
  if (typeof params.id === "string" && /^[\da-f]{8}(-[\da-f]{4}){3}-[\da-f]{12}$/i.test(params.id))
    return <PublicCreatorPage id={params.id} />;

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
