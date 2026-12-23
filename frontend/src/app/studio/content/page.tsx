import { Suspense } from "react";

import { WorkspaceLoading } from "@/shared/ui/workspace";
import { StudioContent } from "@/views/studio/studio-content";

export default function Page() {
  return (
    <Suspense fallback={<WorkspaceLoading label="Загрузка контента" />}>
      <StudioContent />
    </Suspense>
  );
}
