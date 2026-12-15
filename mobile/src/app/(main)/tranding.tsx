import { mockFeed } from "@/mocks/feed";
import { trendingTopics, trendingVideos } from "@/mocks/trending";
import { TrendingPage } from "@/views/trending-page";

export default function TrendingRoute() {
  return (
    <TrendingPage
      creators={mockFeed.creators}
      topics={trendingTopics}
      videos={trendingVideos}
    />
  );
}
