export class KeyedMutex {
  readonly #tails = new Map<string, Promise<undefined>>();

  async runExclusive<T>(key: string, action: () => Promise<T>): Promise<T> {
    const previous = this.#tails.get(key) ?? Promise.resolve(undefined);
    const { promise: current, resolve: release } = Promise.withResolvers<undefined>();
    this.#tails.set(key, current);
    await previous;
    try {
      return await action();
    } finally {
      release(undefined);
      if (this.#tails.get(key) === current) {
        this.#tails.delete(key);
      }
    }
  }
}
