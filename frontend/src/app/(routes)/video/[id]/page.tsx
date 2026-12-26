import type { Metadata } from "next";

import { VideoPage } from "@/views/video-page";

export const metadata: Metadata = { 
    title: "Просмотр видео" 
}

type VideoRouteProps = {
    params: Promise<{ id: string }>;
};

const VideoRoute = async ({ params }: VideoRouteProps) => {
    const { id } = await params;

    return (
        <VideoPage id={id} />
    )
}

export default VideoRoute;