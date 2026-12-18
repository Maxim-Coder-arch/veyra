import { VideoCoverEditor } from "@/features/studio-video/video-cover-editor";
import { StudioUpload } from "@/features/studio-video-upload/ui/studio-upload";
import { useCurrentUser } from "@/shared/model/auth";

export const StudioUploadPage = () => {
  const { data: user } = useCurrentUser();

  return user ? <StudioUpload CoverEditor={VideoCoverEditor} key={user.id} userId={user.id} /> : null;
};
