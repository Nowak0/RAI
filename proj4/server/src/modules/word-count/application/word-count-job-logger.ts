import type { FastifyBaseLogger } from "fastify";
import type { EventSubscriber } from "../../../shared/events/event-bus.ts";
import type { ThreadUsage } from "./text-analysis-executor.ts";
import type { WordCountEvent } from "./word-count-events.ts";

export class WordCountJobLogger {
  readonly #logger: FastifyBaseLogger;

  constructor(logger: FastifyBaseLogger) {
    this.#logger = logger;
  }

  subscribeTo(subscriber: EventSubscriber<WordCountEvent>): void {
    subscriber.subscribe("wordcount.started", ({ payload }) => {
      this.#logger.info(
        `[job ${payload.jobId}] START  tryb=${payload.mode} dir=${payload.directory} pattern=${payload.pattern} files=${payload.fileCount} | ${describe(payload.threads)}`,
      );
    });
    subscriber.subscribe("wordcount.fileProcessed", ({ payload }) => {
      this.#logger.info(
        `[job ${payload.jobId}] plik ${payload.path} → wątek #${payload.threadId} (${payload.durationMs} ms) | ${describe(payload.threads)}`,
      );
    });
    subscriber.subscribe("wordcount.fileFailed", ({ payload }) => {
      this.#logger.warn(
        `[job ${payload.jobId}] plik ${payload.path} → błąd: ${payload.reason} | ${describe(payload.threads)}`,
      );
    });
    subscriber.subscribe("wordcount.finished", ({ payload }) => {
      const failures = payload.failedCount > 0 ? ` (błędy: ${payload.failedCount})` : "";
      this.#logger.info(
        `[job ${payload.jobId}] END    ${payload.fileCount} plików${failures} w ${payload.durationMs} ms | ${describe(payload.threads)}`,
      );
    });
  }
}

function describe(threads: ThreadUsage): string {
  return `wątki zajęte: ${threads.active}/${threads.total}`;
}
