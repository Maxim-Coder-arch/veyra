"use client";

import { FeaturedVideo } from "@/widgets/main-page/featured";
import { HorizontalSection } from "@/widgets/main-page/collections";
import { CreatorShowcase } from "@/widgets/main-page/creator-showcase";
import { EditorialImage } from "@/widgets/main-page/decor";
import { FeedMarquee } from "@/widgets/main-page/feed-marquee";

import { VideoCard } from "@/entities/video";

import { MainPageProps } from "../../model/types";

import styles from "../styles/main-page.module.scss";

export function MainPage({ 
    artwork, 
    creators, 
    discoveries, 
    featured, 
    popular, 
    shorts 
}: MainPageProps) {
  return (
    <>
      <FeaturedVideo videos={featured} />

      <div className={styles.collections}>

        <HorizontalSection 
            id="popular" 
            title="Сейчас в тренде" 
            description="Самые просматриваемые видео недели"
        >
          {popular.map((video) => {
            return <li key={video.id}><VideoCard video={video} /></li>
          })}
        </HorizontalSection>

        <EditorialImage src={artwork} />

        <CreatorShowcase creators={creators} />

        <HorizontalSection id="shorts" title="Shorts" variant="short">
          {shorts.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
        </HorizontalSection>

        <FeedMarquee />

        <HorizontalSection 
            id="discover" 
            title="Мир за кадром" 
            description="Природа, города и путешествия глазами авторов"
        >
          {discoveries.map((video) => {
            return  (
                <li key={video.id}>
                    <VideoCard video={video} />
                </li>
            )
          })}

        </HorizontalSection>

      </div>
    </>
  );
}
