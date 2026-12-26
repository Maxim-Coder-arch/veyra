import type { Metadata } from "next";
import { Suspense } from "react";

import { TrendingPage } from "@/views/trending-page";

export const metadata: Metadata = {
  title: "В тренде",
  description: "То, что быстро набирает интерес на Veyra.",
};

const TrendingRoute = () => {
  return (
    <Suspense fallback={<p role="status">Загружаем тренды…</p>}>
      <TrendingPage />
    </Suspense>
  );
}

export default TrendingRoute;