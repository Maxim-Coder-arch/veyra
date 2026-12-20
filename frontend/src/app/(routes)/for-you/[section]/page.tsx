import { notFound } from "next/navigation";

import { isLibrarySection, librarySectionTitle, UserLibrary } from "@/views/user-library";

interface LibraryRouteProps {
  params: Promise<{ section: string }>;
}

export async function generateMetadata({ params }: LibraryRouteProps) {
  const { section } = await params;
  if (!isLibrarySection(section)) notFound();

  return { title: `${librarySectionTitle(section)} | Ваша библиотека` };
}

export default async function LibrarySectionRoute({ params }: LibraryRouteProps) {
  const { section } = await params;
  if (!isLibrarySection(section)) notFound();

  return <UserLibrary section={section} />;
}
