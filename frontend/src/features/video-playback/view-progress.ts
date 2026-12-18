export class ViewProgressAccumulator {
  private readonly now: () => number;
  private watchedMs = 0;
  private playingSince: number | null = null;
  private lastSentSeconds = 0;

  constructor(now: () => number = () => Date.now()) {
    this.now = now;
  }

  setPlaying(playing: boolean): void {
    if (playing) {
      if (this.playingSince === null) {
        this.playingSince = this.now();
      }
      return;
    }

    if (this.playingSince !== null) {
      this.watchedMs += Math.max(0, this.now() - this.playingSince);
      this.playingSince = null;
    }
  }

  sample(): number {
    if (this.playingSince !== null) {
      const current = this.now();
      this.watchedMs += Math.max(0, current - this.playingSince);
      this.playingSince = current;
    }

    return Math.floor(this.watchedMs / 1000);
  }

  takeReport(minStepSeconds = 10): number | null {
    const seconds = this.sample();
    if (seconds >= this.lastSentSeconds + minStepSeconds) {
      this.lastSentSeconds = seconds;
      return seconds;
    }

    return null;
  }

  finish(): number | null {
    this.setPlaying(false);
    const seconds = this.sample();
    if (seconds > this.lastSentSeconds) {
      this.lastSentSeconds = seconds;
      return seconds;
    }

    return null;
  }
}
