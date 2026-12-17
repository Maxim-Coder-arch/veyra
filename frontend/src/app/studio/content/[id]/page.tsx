import { StudioEditVideo } from "@/views/studio/studio-edit-video";

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <StudioEditVideo id={id} />;
}
