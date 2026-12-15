import { notFound } from "next/navigation";

import { mockFeed, getCreatorVideos } from "@/app/mocks/feed";

import { CreatorPage } from "@/views/creator-page";

export const dynamicParams = false;

export function generateStaticParams() {
  return mockFeed.creators.map(({ id }) => ({ id }));
}

const AuthorRoute = async ({ params }: PageProps<"/authors/[id]">) => {
  const { id } = await params;
  const creator = mockFeed.creators.find((item) => item.id === id);

  if (!creator) {
    notFound();
  }

  return (
    <CreatorPage 
      creator={creator} 
      videos={getCreatorVideos(id)}
    />
  )
}

export default AuthorRoute;