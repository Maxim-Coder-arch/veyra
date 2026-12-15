import type { Metadata } from "next";
import { notFound } from "next/navigation";

import { getAllVideos, getVideoById } from "@/app/mocks/feed";
import { VideoPage } from "@/views/video-page";

export const dynamicParams = false;

export function generateStaticParams() {
    return getAllVideos().map(({ id }) => ({ id }));
}

type VideoRouteProps = {
    params: Promise<{ id: string }>;
};

export async function generateMetadata({
    params,
}: VideoRouteProps): Promise<Metadata> {
    const { id } = await params;
    const video = getVideoById(id);

    if (!video) return {};

    return {
        title: video.title,
        description:
            video.description ?? `${video.title} — ${video.author.name}`,
    };
}

const VideoRoute = async ({ params }: VideoRouteProps) => {
    const { id } = await params;
    const video = getVideoById(id);

    if (!video) notFound();

    return <VideoPage video={video} />;
};

export default VideoRoute;