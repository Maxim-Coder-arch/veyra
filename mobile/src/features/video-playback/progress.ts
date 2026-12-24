type Sample = { position: number; now: number };

export class PlaybackProgress {
  private last: Sample | undefined;
  private seconds = 0;
  private acknowledged = 0;
  private inFlight = false;
  private flushRequested = false;

  sample(position: number, now: number, playing: boolean) {
    if (!playing || !Number.isFinite(position)) {
      this.last = undefined;
      return;
    }
    const previous = this.last;
    this.last = { position, now };
    if (!previous) return;

    const elapsed = (now - previous.now) / 1000;
    const advance = position - previous.position;
    // Large discontinuities are seeks or suspended callbacks, not elapsed playback.
    if (elapsed > 0 && elapsed <= 2 && advance > 0 && advance <= elapsed + 0.5)
      this.seconds += Math.min(advance, elapsed);
  }

  async report(send: (seconds: number) => Promise<unknown>, flush = false): Promise<void> {
    if (this.inFlight) {
      this.flushRequested ||= flush;
      return;
    }
    const whole = Math.floor(this.seconds);
    if (whole - this.acknowledged < (flush ? 1 : 10)) return;
    this.inFlight = true;
    try {
      await send(whole);
      this.acknowledged = whole;
    } catch {
      // A later sample can retry the same cumulative value.
    } finally {
      this.inFlight = false;
      if (this.flushRequested) {
        this.flushRequested = false;
        await this.report(send, true);
      }
    }
  }
}
