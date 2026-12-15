import type { Metadata } from "next";

import { mockFeed } from "@/app/mocks/feed";
import { trendingTopics, trendingVideos } from "@/app/mocks/trending";
import { TrendingPage } from "@/views/trending-page";

export const metadata: Metadata = {
  title: "В тренде",
  description:
    "Самое заметное за неделю: новые маршруты, городские истории и кадры, которые набирают обороты.",
};

const TrendingRoute = () => (
  <TrendingPage
    creators={mockFeed.creators}
    topics={trendingTopics}
    videos={trendingVideos}
  />
);

export default TrendingRoute;
