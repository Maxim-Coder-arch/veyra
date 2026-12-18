export interface FeedImpressionTarget {
  videoId: string;
  position: number;
}

export interface FeedImpressionBatch {
  feedSessionId: string;
  items: FeedImpressionTarget[];
}

export type FeedImpressionSender = (batch: FeedImpressionBatch) => Promise<unknown>;

export interface FeedImpressionTrackerOptions {
  minVisibleRatio?: number;
  minVisibleMs?: number;
  maxBatchSize?: number;
  flushIntervalMs?: number;
  onError?: (error: unknown) => void;
}

const DEFAULT_MIN_VISIBLE_RATIO = 0.5;
const DEFAULT_MIN_VISIBLE_MS = 1000;
const DEFAULT_MAX_BATCH_SIZE = 20;
const DEFAULT_FLUSH_INTERVAL_MS = 3000;

export class FeedImpressionTracker {
  private readonly feedSessionId: string;
  private readonly send: FeedImpressionSender;
  private readonly minVisibleRatio: number;
  private readonly minVisibleMs: number;
  private readonly maxBatchSize: number;
  private readonly onError?: (error: unknown) => void;
  private readonly pending = new Map<string, FeedImpressionTarget>();
  private readonly sent = new Set<string>();
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();
  private readonly interval: ReturnType<typeof setInterval> | null = null;
  private flushing = false;
  private disposed = false;

  constructor(
    feedSessionId: string,
    send: FeedImpressionSender,
    options: FeedImpressionTrackerOptions = {},
  ) {
    this.feedSessionId = feedSessionId;
    this.send = send;
    this.minVisibleRatio = options.minVisibleRatio ?? DEFAULT_MIN_VISIBLE_RATIO;
    this.minVisibleMs = options.minVisibleMs ?? DEFAULT_MIN_VISIBLE_MS;
    this.maxBatchSize = Math.max(1, options.maxBatchSize ?? DEFAULT_MAX_BATCH_SIZE);
    this.onError = options.onError;

    const flushIntervalMs = options.flushIntervalMs ?? DEFAULT_FLUSH_INTERVAL_MS;
    if (flushIntervalMs > 0) {
      this.interval = setInterval(() => {
        void this.flush();
      }, flushIntervalMs);
    }
  }

  setVisibility(videoId: string, position: number, visibleRatio: number): void {
    if (this.disposed || this.sent.has(videoId) || this.pending.has(videoId)) {
      return;
    }

    if (visibleRatio >= this.minVisibleRatio) {
      if (this.timers.has(videoId)) {
        return;
      }

      const timer = setTimeout(() => {
        this.timers.delete(videoId);
        this.enqueue({ videoId, position });
      }, this.minVisibleMs);
      this.timers.set(videoId, timer);
      return;
    }

    const timer = this.timers.get(videoId);
    if (timer !== undefined) {
      clearTimeout(timer);
      this.timers.delete(videoId);
    }
  }

  async flush(): Promise<void> {
    if (this.flushing || this.pending.size === 0) {
      return;
    }

    const items = Array.from(this.pending.values());
    this.pending.clear();
    for (const item of items) {
      this.sent.add(item.videoId);
    }

    this.flushing = true;
    let failed = false;
    try {
      await this.send({ feedSessionId: this.feedSessionId, items });
    } catch (error) {
      failed = true;
      for (const item of items) {
        this.sent.delete(item.videoId);
        if (!this.disposed) {
          this.pending.set(item.videoId, item);
        }
      }
      this.onError?.(error);
    } finally {
      this.flushing = false;
    }

    if (!failed && this.pending.size >= this.maxBatchSize) {
      await this.flush();
    }
  }

  dispose(): void {
    if (this.disposed) {
      return;
    }

    this.disposed = true;
    for (const timer of this.timers.values()) {
      clearTimeout(timer);
    }
    this.timers.clear();
    if (this.interval !== null) {
      clearInterval(this.interval);
    }
    void this.flush();
  }

  private enqueue(target: FeedImpressionTarget): void {
    if (this.disposed || this.sent.has(target.videoId) || this.pending.has(target.videoId)) {
      return;
    }

    this.pending.set(target.videoId, target);
    if (this.pending.size >= this.maxBatchSize) {
      void this.flush();
    }
  }
}
