import { notFound } from "next/navigation";
import { Suspense } from "react";

import { isTrendingType, trendingSections } from "@/shared/config/navigation/trending";
import { TrendingRankPage } from "@/views/trending-page";

type TrendingRankRouteProps = {
  params: Promise<{ section: string }>;
};

export const dynamicParams = false;

export const generateStaticParams = () => {
  return Object.keys(trendingSections).map((section) => ({ section }));
}

export const generateMetadata = async ({ params }: TrendingRankRouteProps) => {
  const { section } = await params;

  if (!isTrendingType(section)) {
    notFound()
  }

  return { 
    title: trendingSections[section].title 
  }
}

const TrendingRankRoute = async ({ params }: TrendingRankRouteProps) => {
  const { section } = await params;

  if (!isTrendingType(section)) {
    notFound()
  }

  return (
    <Suspense fallback={<p role="status">Загружаем подборку…</p>}>
      <TrendingRankPage type={section} />
    </Suspense>
  );
}

export default TrendingRankRoute;