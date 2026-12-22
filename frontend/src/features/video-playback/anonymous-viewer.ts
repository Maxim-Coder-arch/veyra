const storageKey = "veyra-anonymous-viewer-id";
const uuid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
type TabClaim = "claimed" | "occupied" | "unavailable";
let tabIdentity: Promise<string | undefined> | undefined;

export async function getAnonymousViewerId(viewerId: string | null): Promise<string | undefined> {
  if (viewerId !== null || typeof window === "undefined") return undefined;

  tabIdentity ??= resolveTabIdentity(window);
  return tabIdentity;
}

async function resolveTabIdentity(browser: Window): Promise<string | undefined> {
  try {
    const stored = browser.sessionStorage.getItem(storageKey);
    if (stored && uuid.test(stored) && stored !== "00000000-0000-0000-0000-000000000000") {
      const claim = await claimTabIdentity(browser, stored);
      if (claim === "claimed" || (claim === "unavailable" && isReload(browser))) return stored;
    }

    const id = browser.crypto.randomUUID();
    await claimTabIdentity(browser, id);
    browser.sessionStorage.setItem(storageKey, id);
    return id;
  } catch {
    // Playback stays available when the browser blocks storage or UUID generation.
    return undefined;
  }
}

function isReload(browser: Window): boolean {
  // A duplicated or opener-created tab can inherit a copy of sessionStorage.
  const navigation = browser.performance?.getEntriesByType?.("navigation")[0];
  return navigation !== undefined && "type" in navigation && navigation.type === "reload";
}

async function claimTabIdentity(browser: Window, id: string): Promise<TabClaim> {
  try {
    const locks = browser.navigator.locks;
    if (!locks) return "unavailable";

    return await new Promise<TabClaim>((resolve, reject) => {
      void locks.request(`${storageKey}:${id}`, { ifAvailable: true }, (lock) => {
        resolve(lock ? "claimed" : "occupied");
        if (!lock) return;

        return new Promise<void>((release) => {
          browser.addEventListener("pagehide", () => {
            tabIdentity = undefined;
            release();
          }, { once: true });
        });
      }).catch(reject);
    });
  } catch {
    return "unavailable";
  }
}
