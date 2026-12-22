import type { Metadata } from "next";

import { TrendingPage } from "@/views/trending-page";

export const metadata: Metadata = {
  title: "В тренде",
  description: "То, что быстро набирает интерес на Veyra.",
};

export default function TrendingRoute() {
  return <TrendingPage />;
}
