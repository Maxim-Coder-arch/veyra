"use client";

import { StudioUpload } from "@/features/studio-video-upload/ui/studio-upload";
import { useCurrentUser } from "@/shared/model/auth";

export function StudioUploadPage() {
  const { data: user } = useCurrentUser();
  return user ? <StudioUpload key={user.id} userId={user.id} /> : null;
}
