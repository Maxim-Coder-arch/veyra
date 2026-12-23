import { Suspense } from "react";

import { WorkspaceLoading } from "@/shared/ui/workspace";
import { StudioCommentsPage } from "@/views/studio/studio-comments";

export default function Page() {
  return (
    <Suspense fallback={<WorkspaceLoading label="Загрузка комментариев" />}>
      <StudioCommentsPage />
    </Suspense>
  );
}
