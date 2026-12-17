import { notFound } from "next/navigation";

import { AccountSection } from "@/views/settings-page/ui/account-settings";
import { NotificationsSection, PrivacySection } from "@/views/settings-page/ui/policy-settings";
import { PreferencesSection } from "@/views/settings-page/ui/preferences-settings";

const sections = {
  account: AccountSection,
  privacy: PrivacySection,
  notifications: NotificationsSection,
  preferences: PreferencesSection,
};

export function generateStaticParams() {
  return Object.keys(sections).map((section) => ({ section }));
}

export default async function Page({ params }: { params: Promise<{ section: string }> }) {
  const { section } = await params;
  if (!Object.hasOwn(sections, section)) notFound();

  const Section = sections[section as keyof typeof sections];
  return <Section />;
}
