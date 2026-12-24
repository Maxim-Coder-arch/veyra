import type { Metadata } from "next";

import { MainPage } from "@/views/main-page";

export const metadata: Metadata = { title: "Лента видео" };

export default function VideoFeedRoute() {
  return <MainPage videosOnly />;
}
