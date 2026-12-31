"use client";

import { FeedMore } from "@/shared/ui/feed-more";
import { Search } from "lucide-react";

import { useChannelCatalog } from "../model/use-channel-catalog";
import styles from "./authors-page.module.scss";
import { ChannelCatalogCard, ChannelCatalogCardSkeleton } from "@/widgets/channel-catalog-card";

export function AuthorsPage() {
  const { catalog, channels, changingSearch, input, changeSearch, search } = useChannelCatalog();
  const initialLoading = catalog.isPending || (changingSearch && channels.length === 0);
  const showError = catalog.isError && !catalog.isFetchNextPageError && !changingSearch;
  const status = catalog.isFetchingNextPage
    ? "Загружаем следующие каналы…"
    : changingSearch || catalog.isPending
      ? input.trim() ? "Ищем каналы…" : "Загружаем каталог…"
      : "";

  return (
    <section aria-labelledby="authors-title" className={styles.page}>
      <header className={styles.header}>
        <h1 id="authors-title">Авторы</h1>
        <div className={styles.search} role="search">
          <Search aria-hidden="true" />
          <input aria-label="Поиск по названию или имени канала" maxLength={100}
            onChange={(event) => changeSearch(event.currentTarget.value)}
            placeholder="Название канала или @имя" type="search" value={input} />
        </div>
      </header>

      <p className={styles.status} role="status">{status}</p>
      <div aria-busy={Boolean(status)} className={styles.results}>
        {initialLoading && <div className={styles.cards}>
          <ChannelCatalogCardSkeleton />
          <ChannelCatalogCardSkeleton />
        </div>}

        {channels.length > 0 && <ul aria-label="Каналы" className={styles.cards}>
          {channels.map((channel) => (
            <li key={channel.id}><ChannelCatalogCard channel={channel} /></li>
          ))}
        </ul>}

        {showError && <div className={styles.state}>
          <p role="alert">Не удалось {channels.length ? "обновить" : "загрузить"} каталог.</p>
          <button disabled={catalog.isFetching} onClick={() => void catalog.refetch()} type="button">Повторить</button>
        </div>}

        {!initialLoading && !showError && !changingSearch && !catalog.hasNextPage && channels.length === 0 && (
          <p className={styles.state}>{search ? "По вашему запросу каналы не найдены." : "Публичных каналов пока нет."}</p>
        )}

        {!changingSearch && !showError && catalog.hasNextPage && (
          <div className={styles.state}>
            {catalog.isFetchNextPageError ? (
              <>
                <p role="alert">Не удалось загрузить следующую страницу.</p>
                <button disabled={catalog.isFetching} onClick={() => void catalog.fetchNextPage({ cancelRefetch: false })}
                  type="button">Повторить</button>
              </>
            ) : (
              <FeedMore key={search} busy={catalog.isFetching} fetchNextPage={catalog.fetchNextPage} />
            )}
          </div>
        )}
      </div>
    </section>
  );
}
