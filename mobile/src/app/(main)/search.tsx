import { useLocalSearchParams } from "expo-router";

import { SearchPage } from "@/views/search-page";

export default function SearchRoute() {
  const params = useLocalSearchParams<{ q?: string }>();
  const query = typeof params.q === "string" ? params.q.trim() : "";

  return <SearchPage initialQuery={query} />;
}
