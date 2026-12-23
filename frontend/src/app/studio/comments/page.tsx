import { isChannelId } from "@/shared/config/navigation";
import { StudioCommentsPage } from "@/views/studio/studio-comments";

export default async function Page({ searchParams }: {
  searchParams: Promise<{ focus?: string | string[] }>;
}) {
  const { focus } = await searchParams;
  return <StudioCommentsPage key={String(focus)} focus={typeof focus === "string" && isChannelId(focus) ? focus : undefined} />;
}
