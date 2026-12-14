import type { Creator } from "@/entities/creator";
import { VideoCard, type FeaturedVideoData, type FeedVideo } from "@/entities/video";
import { CreatorShowcase } from "../collections/creator-showcase";
import { HorizontalSection } from "../collections/horizontal-section";
import { EditorialImage } from "../decor/editorial-image";
import { FeedMarquee } from "../decor/feed-marquee";
import { FeaturedVideo } from "../featured/featured-video";
import styles from "./main-page.module.scss";

interface MainPageProps {
  creators: readonly Creator[];
  featured: readonly FeaturedVideoData[];
  popular: readonly FeedVideo[];
  shorts: readonly FeedVideo[];
  discoveries: readonly FeedVideo[];
  artwork: string;
}

export function MainPage({ artwork, creators, discoveries, featured, popular, shorts }: MainPageProps) {
  return (
    <>
      <FeaturedVideo videos={featured} />
      <div className={styles.collections}>
        <HorizontalSection id="popular" title="Сейчас в тренде" description="Самые просматриваемые видео недели">
          {popular.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
        </HorizontalSection>
        <EditorialImage src={artwork} />
        <CreatorShowcase creators={creators} />
        <HorizontalSection id="shorts" title="Shorts" variant="short">
          {shorts.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
        </HorizontalSection>
        <FeedMarquee />
        <HorizontalSection id="discover" title="Мир за кадром" description="Природа, города и путешествия глазами авторов">
          {discoveries.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
        </HorizontalSection>
      </div>
    </>
  );
}
