import { Suspense } from "react";

import { WorkspaceLoading } from "@/shared/ui/workspace";
import { StudioAnalyticsPage } from "@/views/studio/studio-analytics";

export default function Page() {
  return (
    <Suspense fallback={<WorkspaceLoading label="Загрузка аналитики" />}>
      <StudioAnalyticsPage />
    </Suspense>
  );
}
