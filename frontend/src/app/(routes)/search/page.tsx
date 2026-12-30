import type { Metadata } from "next";

import { CategoryResults } from "@/views/search-page/ui/layer/category-results";
import { SearchPage } from "@/views/search-page/ui/layer/search-page";

export const metadata: Metadata = {
    title: "Поиск",
};

type SearchRouteProps = {
    searchParams: Promise<{ q?: string | string[]; types?: string | string[]; categoryId?: string | string[] }>;
};

const SearchRoute = async ({ searchParams }: SearchRouteProps) => {
    const params = await searchParams;
    if (typeof params.categoryId === "string" && params.categoryId) {
        return <CategoryResults key={params.categoryId} categoryId={params.categoryId} />;
    }

    const query = typeof params.q === "string" ? params.q : "";

    return (
        <SearchPage query={query} routeTypes={params.types} />
    );
};

export default SearchRoute;