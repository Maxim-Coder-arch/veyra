import { HorizontalSection } from "@/widgets/main-page/collections";

import type { CreatorShowcaseProps } from "../../model/type";

import { CreatorCard } from "./components/creator-card";

export function CreatorShowcase({ creators }: CreatorShowcaseProps) {
  return (
    <HorizontalSection
      id="creators"
      title="Популярные авторы"
      variant="creator"
    >
      {creators.map((creator) => (
        <CreatorCard creator={creator} key={creator.id} />
      ))}
    </HorizontalSection>
  );
}
