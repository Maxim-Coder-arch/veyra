import { contentReturnHref } from "@/views/studio/content/content-location";
import { StudioEditVideo } from "@/views/studio/studio-edit-video";

export default async function Page({ params, searchParams }: {
  params: Promise<{ id: string }>;
  searchParams: Promise<{ from?: string | string[] }>;
}) {
  const [{ id }, { from }] = await Promise.all([params, searchParams]);
  return <StudioEditVideo backHref={contentReturnHref(typeof from === "string" ? from : null)} id={id} key={id} />;
}
