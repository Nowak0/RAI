import type { TextStatistics } from "../domain/text-statistics.ts";

export interface TextAnalysis {
  readonly statistics: TextStatistics;
  readonly threadId: number;
  readonly durationMs: number;
}

export interface ThreadUsage {
  readonly active: number;
  readonly total: number;
}

export interface TextAnalysisExecutor {
  analyze(filePath: string): Promise<TextAnalysis>;
  threadUsage(): ThreadUsage;
}
