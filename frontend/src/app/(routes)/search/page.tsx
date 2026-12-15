import type { Metadata } from "next";

import { searchVideos } from "@/app/mocks/feed";
import { SearchPage } from "@/views/search-page/ui/layer/search-page";

export const metadata: Metadata = {
    title: "Поиск",
};

type SearchRouteProps = {
    searchParams: Promise<{ q?: string | string[] }>;
};

const SearchRoute = async ({ searchParams }: SearchRouteProps) => {
    const params = await searchParams;
    const query = typeof params.q === "string" ? params.q.trim() : "";

    return (
        <SearchPage query={query} videos={searchVideos(query)} />
    );
};

export default SearchRoute;