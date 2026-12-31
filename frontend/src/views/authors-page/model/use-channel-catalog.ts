import { uniqueItems } from "@/shared/lib/pagination";
import { keepPreviousData, useInfiniteQuery } from "@tanstack/react-query";
import { useEffect, useState } from "react";

import { channelCatalogOptions } from "@/entities/channel";

const searchDelayMs = 300;

export function useChannelCatalog() {
  const [input, setInput] = useState("");
  const [debounced, setDebounced] = useState("");
  const term = input.trim();
  const search = term ? debounced : "";

  useEffect(() => {
    if (!term) return;
    const timeout = window.setTimeout(() => setDebounced(term), searchDelayMs);
    return () => window.clearTimeout(timeout);
  }, [term]);

  function changeSearch(value: string) {
    setInput(value);
    if (!value.trim()) setDebounced("");
  }

  const catalog = useInfiniteQuery({
    ...channelCatalogOptions(search),
    placeholderData: keepPreviousData,
  });
  const changingSearch = term !== search || catalog.isPlaceholderData;
  const channels = uniqueItems(catalog.data?.pages, channel => channel.id);

  return { catalog, channels, changingSearch, input, changeSearch, search };
}
