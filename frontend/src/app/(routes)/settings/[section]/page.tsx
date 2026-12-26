import { notFound } from "next/navigation";

import { AccountSection } from "@/views/settings-page/ui/account-settings";
import { NotificationsSection, PrivacySection } from "@/views/settings-page/ui/policy-settings";
import { PreferencesSection } from "@/views/settings-page/ui/preferences-settings";

type Params = { params: Promise<{ section: string }> }

const sections = {
  account: AccountSection,
  privacy: PrivacySection,
  notifications: NotificationsSection,
  preferences: PreferencesSection,
};

export const generateStaticParams = () => {
  return Object.keys(sections).map((section) => ({ section }));
}

const Page = async ({ params }: Params) => {
  const { section } = await params;

  if (!Object.hasOwn(sections, section)) {
    notFound()
  }

  const Section = sections[section as keyof typeof sections];

  return (
    <Section />
  )
}

export default Page;