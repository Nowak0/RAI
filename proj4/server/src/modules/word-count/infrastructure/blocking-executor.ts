import { readFileSync } from "node:fs";
import { performance } from "node:perf_hooks";
import { threadId } from "node:worker_threads";
import type {
  TextAnalysis,
  TextAnalysisExecutor,
  ThreadUsage,
} from "../application/text-analysis-executor.ts";
import { calculateTextStatistics } from "../domain/text-statistics.ts";

export class BlockingExecutor implements TextAnalysisExecutor {
  analyze(filePath: string): Promise<TextAnalysis> {
    const startedAt = performance.now();
    const statistics = calculateTextStatistics(readFileSync(filePath, "utf8"));
    const durationMs = Math.round(performance.now() - startedAt);
    return Promise.resolve({ statistics, threadId, durationMs });
  }

  threadUsage(): ThreadUsage {
    return { active: 1, total: 1 };
  }
}
