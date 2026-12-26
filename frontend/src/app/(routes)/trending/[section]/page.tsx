import { notFound } from "next/navigation";
import { Suspense } from "react";

import { isTrendingType, trendingSections } from "@/shared/config/navigation/trending";
import { TrendingRankPage } from "@/views/trending-page";

type TrendingRankRouteProps = {
  params: Promise<{ section: string }>;
};

export const dynamicParams = false;

export function generateStaticParams() {
  return Object.keys(trendingSections).map((section) => ({ section }));
}

export async function generateMetadata({ params }: TrendingRankRouteProps) {
  const { section } = await params;
  if (!isTrendingType(section)) notFound();

  return { title: trendingSections[section].title };
}

export default async function TrendingRankRoute({ params }: TrendingRankRouteProps) {
  const { section } = await params;
  if (!isTrendingType(section)) notFound();

  return (
    <Suspense fallback={<p role="status">Загружаем подборку…</p>}>
      <TrendingRankPage type={section} />
    </Suspense>
  );
}
