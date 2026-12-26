import { notFound } from "next/navigation";

import { ShortsPage } from "@/views/shorts-page";

export const metadata = { 
  title: "Shorts | Veyra" 
}

type Params = { params: Promise<{ video?: string[] }> };

const Page = async ({ params }: Params) => {
  const { video } = await params;

  const regExp = video && (video.length !== 1 || !/^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(video[0]));

  if (regExp) {
    notFound();
  }

  return (
    <ShortsPage
     key={video?.[0] ?? "feed"} 
     entryId={video?.[0].toLowerCase()} 
    />
  )
}

export default Page;