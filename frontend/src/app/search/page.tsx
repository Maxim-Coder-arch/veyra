import type { Metadata } from "next";

import { SearchPage } from "@/views/search";

export const metadata: Metadata = {
  title: "Поиск",
};

type SearchRouteProps = {
  searchParams: Promise<{ q?: string | string[] }>;
};

export default async function SearchRoute({
  searchParams,
}: SearchRouteProps) {
  const params = await searchParams;
  const query = Array.isArray(params.q) ? params.q[0] : params.q;

  return <SearchPage query={query ?? ""} />;
}
