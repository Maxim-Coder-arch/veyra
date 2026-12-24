import { notFound } from "next/navigation";

import { isChannelId } from "@/shared/config/navigation";
import { ChannelPage } from "@/views/channel-page";

export default async function Page({ params }: {
  params: Promise<{ id: string; section?: string[] }>;
}) {
  const { id, section = [] } = await params;
  const [tab] = section;

  if (!isChannelId(id) || section.length > 1 ||
      (tab !== undefined && tab !== "videos" && tab !== "shorts" && tab !== "about")) {
    notFound();
  }

  return <ChannelPage channelId={id.toLowerCase()} tab={tab ?? "home"} />;
}
