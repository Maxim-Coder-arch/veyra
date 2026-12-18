"use client";

import { VideoMetadataFields } from "@/entities/video/studio/metadata-fields";
import type { VideoFields } from "@/entities/video/studio";
import { workspace } from "@/shared/ui/workspace";

export const emptyVideoFields: VideoFields = {
  title: "", description: "", categoryId: "", visibility: "Private",
};

export function UploadMetadata(props: Parameters<typeof VideoMetadataFields>[0]) {
  return (
    <section aria-labelledby="upload-metadata-title" className={workspace.panel}>
      <h2 id="upload-metadata-title">Информация о видео</h2>
      <VideoMetadataFields {...props} />
    </section>
  );
}
