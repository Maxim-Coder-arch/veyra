import { ImageIcon, Settings2 } from "lucide-react";

import { Link } from "@/shared/ui/link";

import { useChannelImage, type ChannelInfo } from "@/entities/channel";
import { getInitials } from "@/shared/lib/user-initials";
import { workspace } from "@/shared/ui/workspace";

import styles from "./studio-channel-card.module.scss";

export const StudioChannelCard = ({ channel, preview = false }: { channel: ChannelInfo; preview?: boolean }) => {
  const avatar = useChannelImage(channel.avatarUrl);
  const banner = useChannelImage(channel.bannerUrl);

  return (
    <section aria-label={preview ? "Предпросмотр канала" : "Ваш канал"} className={styles.card}>
      <div className={styles.cover}>
        {banner ? <img alt="" src={banner} /> : <ImageIcon aria-hidden="true" />}
      </div>
      <div className={styles.content}>
        <div className={styles.identity}>
          <div className={styles.avatar}>
            {avatar ? <img alt="" src={avatar} /> : getInitials(channel.name, channel.slug)}
          </div>
          <div className={styles.copy}>
            <p className={styles.slug}>@{channel.slug}</p>
            <h2>{channel.name}</h2>
          </div>
        </div>
        {!preview && (
          <Link className={workspace.button} href="/studio/settings">
            <Settings2 aria-hidden="true" /> Настроить канал
          </Link>
        )}
        {channel.description && <p className={styles.description}>{channel.description}</p>}
      </div>
    </section>
  );
};
