import type { BusEvent } from "../../../shared/events/event-bus.ts";
import type { ThreadUsage } from "./text-analysis-executor.ts";

export type ExecutionMode = "parallel" | "blocking";

export type WordCountEvent =
  | BusEvent<
      "wordcount.started",
      {
        readonly jobId: string;
        readonly directory: string;
        readonly pattern: string;
        readonly mode: ExecutionMode;
        readonly fileCount: number;
        readonly threads: ThreadUsage;
      }
    >
  | BusEvent<
      "wordcount.fileProcessed",
      {
        readonly jobId: string;
        readonly path: string;
        readonly words: number;
        readonly sentences: number;
        readonly threadId: number;
        readonly durationMs: number;
        readonly threads: ThreadUsage;
      }
    >
  | BusEvent<
      "wordcount.fileFailed",
      {
        readonly jobId: string;
        readonly path: string;
        readonly reason: string;
        readonly threads: ThreadUsage;
      }
    >
  | BusEvent<
      "wordcount.finished",
      {
        readonly jobId: string;
        readonly fileCount: number;
        readonly failedCount: number;
        readonly durationMs: number;
        readonly threads: ThreadUsage;
      }
    >;
