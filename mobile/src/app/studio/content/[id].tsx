import { useLocalSearchParams } from "expo-router";

import { NotFoundPage } from "@/views/not-found-page";
import { StudioEditVideo } from "@/views/studio";

export default function StudioEditVideoRoute() {
  const params = useLocalSearchParams<{ id?: string }>();
  const id = typeof params.id === "string" ? params.id : "";

  if (!id) return <NotFoundPage />;

  return <StudioEditVideo id={id} />;
}
