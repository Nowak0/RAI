import type {
  TextAnalysis,
  TextAnalysisExecutor,
  ThreadUsage,
} from "../application/text-analysis-executor.ts";
import type { WorkerPool } from "./worker-pool.ts";

export const textAnalysisWorkerScript = new URL("./text-analysis.worker.ts", import.meta.url);

export class WorkerPoolExecutor implements TextAnalysisExecutor {
  readonly #pool: WorkerPool<string, TextAnalysis>;

  constructor(pool: WorkerPool<string, TextAnalysis>) {
    this.#pool = pool;
  }

  analyze(filePath: string): Promise<TextAnalysis> {
    return this.#pool.run(filePath);
  }

  threadUsage(): ThreadUsage {
    return { active: this.#pool.activeCount, total: this.#pool.size };
  }
}
