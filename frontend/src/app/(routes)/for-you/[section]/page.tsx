import { notFound } from "next/navigation";

import { isLibrarySection, librarySectionTitle, UserLibrary } from "@/views/user-library";

interface LibraryRouteProps {
  params: Promise<{ section: string }>;
}

export const generateMetadata = async ({ params }: LibraryRouteProps) => {
  const { section } = await params;

  if (!isLibrarySection(section)) {
    notFound()
  }

  return { 
    title: `${librarySectionTitle(section)} | Ваша библиотека` 
  }
}

const LibrarySectionRoute = async ({ params }: LibraryRouteProps) => {
  const { section } = await params;

  if (!isLibrarySection(section)) {
    notFound()
  }

  return (
    <UserLibrary section={section} />
  )
}

export default LibrarySectionRoute;