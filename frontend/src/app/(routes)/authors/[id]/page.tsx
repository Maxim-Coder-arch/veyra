import { notFound } from "next/navigation";
import { mockFeed, getCreatorVideos } from "@/app/mocks/feed";
import { CreatorPage } from "@/views/creator-page";

export const dynamicParams = false;

export function generateStaticParams() {
  return mockFeed.creators.map(({ id }) => ({ id }));
}

export default async function AuthorRoute({ params }: PageProps<"/authors/[id]">) {
  const { id } = await params;
  const creator = mockFeed.creators.find((item) => item.id === id);
  if (!creator) notFound();
  return <CreatorPage creator={creator} videos={getCreatorVideos(id)} />;
}
