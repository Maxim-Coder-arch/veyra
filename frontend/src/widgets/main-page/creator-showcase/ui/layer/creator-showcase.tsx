import { HorizontalSection } from "@/widgets/main-page/collections";

import type { CreatorShowcaseProps } from "../../model/type";

import { CreatorCard } from "./components/creator-card";

export const CreatorShowcase = ({ creators }: CreatorShowcaseProps) => (
  <HorizontalSection
    id="creators"
    title="Популярные авторы"
    variant="creator"
  >
    {creators.map((creator) => (
      <CreatorCard key={creator.id} creator={creator} />
    ))}
  </HorizontalSection>
);