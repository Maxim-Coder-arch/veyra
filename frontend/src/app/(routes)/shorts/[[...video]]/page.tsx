import { notFound } from "next/navigation";

import { ShortsPage } from "@/views/shorts-page";

export const metadata = { title: "Shorts | Veyra" };

export default async function Page({ params }: { params: Promise<{ video?: string[] }> }) {
  const { video } = await params;
  if (video && (video.length !== 1 || !/^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(video[0]))) {
    notFound();
  }

  return <ShortsPage key={video?.[0] ?? "feed"} entryId={video?.[0].toLowerCase()} />;
}
