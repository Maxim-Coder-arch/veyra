import { History, Search, TrendingUp, X } from "lucide-react";
import { useEffect } from "react";
import type { useSuggestions } from "./use-suggestions";
import styles from "./suggestions.module.scss";

interface Props {
  id: string;
  active: number;
  model: ReturnType<typeof useSuggestions>;
  choose: (value: string) => void;
  reset: () => void;
  short: boolean;
}

export function Suggestions({ id, active, model, choose, reset, short }: Props) {
  const { items, failed, pending, removal } = model;

  useEffect(() => {
    document.getElementById(id + active)?.scrollIntoView({ block: "nearest" });
  }, [id, active]);

  function remove(historyId?: string) {
    if (removal.isPending) return;
    reset();
    removal.mutate(historyId);
  }

  return (
    <div className={styles.panel}>
      <div role="listbox" id={id} aria-label="Подсказки поиска" aria-busy={pending}>
        {items.map(({ query, source, historyId }, index) => {
          const personal = source === "history";
          const Icon = personal ? History : source === "title" ? Search : TrendingUp;
          const label = personal ? "История" : source === "title" ? "Название видео" : "Популярное";
          return (
            <div className={styles.row} key={historyId ?? source + ":" + query} role="presentation">
              <div role="option" id={id + index} aria-selected={active === index}
                aria-label={label + ": " + query}
                onMouseDown={event => event.preventDefault()} onClick={() => choose(query)}>
                <Icon aria-hidden="true" />
                <span>{query}</span>
              </div>
              {personal && historyId && (
                <button type="button" aria-label={"Удалить из истории: " + query}
                  disabled={removal.isPending} onClick={() => remove(historyId)}>
                  <X aria-hidden="true" />
                </button>
              )}
            </div>
          );
        })}
      </div>
      <div role="status">
        {removal.isError ? <p>Не удалось удалить историю. Попробуйте ещё раз.</p>
          : failed ? <p>Не удалось загрузить подсказки.</p>
          : pending ? <p>Загрузка…</p>
          : !items.length && <p>{short ? "Введите ещё один символ" : "Нет подсказок"}</p>}
      </div>
      {items.some(item => item.source === "history") && (
        <button type="button" className={styles.clear} disabled={removal.isPending}
          onClick={() => remove()}>Очистить всю историю поиска</button>
      )}
    </div>
  );
}
