import type { Metadata } from "next";

import { MainPage } from "@/views/main-page";

export const metadata: Metadata = { 
  title: "Лента видео" 
}

const VideoFeedRoute = () => {
  return <MainPage videosOnly />;
}

export default VideoFeedRoute;