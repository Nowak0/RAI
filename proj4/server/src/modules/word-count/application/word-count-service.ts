import { randomUUID } from "node:crypto";
import { join, resolve } from "node:path";
import { performance } from "node:perf_hooks";
import type { EventPublisher } from "../../../shared/events/event-bus.ts";
import type { FileCountResult } from "./file-count-result.ts";
import type { FileFinder } from "./file-finder.ts";
import type { TextAnalysisExecutor } from "./text-analysis-executor.ts";
import type { ExecutionMode, WordCountEvent } from "./word-count-events.ts";

export interface WordCountRequest {
  readonly directory: string;
  readonly pattern: string;
  readonly mode: ExecutionMode;
}

interface WordCountJob {
  readonly id: string;
  readonly directory: string;
  readonly executor: TextAnalysisExecutor;
}

export class WordCountService {
  readonly #finder: FileFinder;
  readonly #executors: Readonly<Record<ExecutionMode, TextAnalysisExecutor>>;
  readonly #events: EventPublisher<WordCountEvent>;

  constructor(
    finder: FileFinder,
    executors: Readonly<Record<ExecutionMode, TextAnalysisExecutor>>,
    events: EventPublisher<WordCountEvent>,
  ) {
    this.#finder = finder;
    this.#executors = executors;
    this.#events = events;
  }

  async count(request: WordCountRequest): Promise<FileCountResult[]> {
    const directory = resolve(request.directory);
    const files = await this.#finder.find(directory, request.pattern);
    const job: WordCountJob = {
      id: randomUUID().slice(0, 8),
      directory,
      executor: this.#executors[request.mode],
    };
    const startedAt = performance.now();

    this.#events.publish({
      type: "wordcount.started",
      payload: {
        jobId: job.id,
        directory,
        pattern: request.pattern,
        mode: request.mode,
        fileCount: files.length,
        threads: job.executor.threadUsage(),
      },
    });

    const results = await Promise.all(files.map((path) => this.#countFile(job, path)));

    this.#events.publish({
      type: "wordcount.finished",
      payload: {
        jobId: job.id,
        fileCount: files.length,
        failedCount: results.filter((result) => result.status === "failed").length,
        durationMs: Math.round(performance.now() - startedAt),
        threads: job.executor.threadUsage(),
      },
    });

    return results;
  }

  async #countFile(job: WordCountJob, path: string): Promise<FileCountResult> {
    try {
      const analysis = await job.executor.analyze(join(job.directory, path));
      this.#events.publish({
        type: "wordcount.fileProcessed",
        payload: {
          jobId: job.id,
          path,
          ...analysis.statistics,
          threadId: analysis.threadId,
          durationMs: analysis.durationMs,
          threads: job.executor.threadUsage(),
        },
      });
      return { path, status: "counted", ...analysis.statistics };
    } catch (error) {
      const reason = error instanceof Error ? error.message : String(error);
      this.#events.publish({
        type: "wordcount.fileFailed",
        payload: { jobId: job.id, path, reason, threads: job.executor.threadUsage() },
      });
      return { path, status: "failed" };
    }
  }
}
