import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { parameters, type SearchParameters } from "./parameters";
import { resultOptions } from "./results";

export function useChangeResults(viewer: string) {
  const client = useQueryClient();
  const router = useRouter();
  return (query: string, filters: SearchParameters) => {
    const { queryKey } = resultOptions(viewer, query, filters);
    // Explicit changes start fresh. History navigation can reuse its original pages.
    client.removeQueries({ queryKey, exact: true, type: "inactive" });
    router.push("/search?" + parameters(filters, query));
  };
}
