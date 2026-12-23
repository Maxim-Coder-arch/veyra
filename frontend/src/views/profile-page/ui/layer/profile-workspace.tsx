import { useUnsavedChanges } from "@/shared/lib/unsaved-changes";
import type { UserProfile } from "@/shared/model/profile";

import { useProfileAvatar } from "../../model/use-profile-avatar";
import { useProfileDetails } from "../../model/use-profile-details";
import styles from "../styles/profile-workspace.module.scss";
import { ProfileAccountDetails } from "./components/profile-account-details";
import { ProfileIdentity } from "./components/profile-identity";
import { ProfilePersonalDetails } from "./components/profile-personal-details";

export function ProfileWorkspace({ profile }: { profile: UserProfile }) {
  const avatar = useProfileAvatar(profile);
  const details = useProfileDetails(profile);
  const saving = avatar.isBusy || details.isSaving;

  useUnsavedChanges(details.isDirty || Boolean(avatar.pendingFile));

  return (
    <div className={styles.page}>
      <ProfileIdentity avatar={avatar} profile={profile} saving={saving} />
      <ProfilePersonalDetails details={details} profile={profile} saving={saving} />
      <ProfileAccountDetails profile={profile} />
    </div>
  );
}
