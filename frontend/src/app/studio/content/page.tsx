import { studioStatusFilters } from "@/entities/studio";
import { StudioContent } from "@/views/studio/studio-content";

export default async function Page({ searchParams }: {
  searchParams: Promise<{ status?: string | string[] }>;
}) {
  const { status } = await searchParams;
  const filter = studioStatusFilters.find((item) => item === status);
  return <StudioContent key={filter ?? "all"} status={filter} />;
}
