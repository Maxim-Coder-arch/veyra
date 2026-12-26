import { notFound } from "next/navigation";

import { isChannelId } from "@/shared/config/navigation";
import { ChannelPage } from "@/views/channel-page";

interface IParams {
  params: Promise<{ id: string; section?: string[] }>;
}

const Page = async ({ params }: IParams) => {
  const { id, section = [] } = await params;
  const [tab] = section;
  const condition = !isChannelId(id) || section.length > 1 || (tab !== undefined && tab !== "videos" && tab !== "shorts" && tab !== "about")

  if (condition) {
    notFound();
  }

  return (
    <ChannelPage 
      channelId={id.toLowerCase()}
      tab={tab ?? "home"} 
    />
  )
}

export default Page;