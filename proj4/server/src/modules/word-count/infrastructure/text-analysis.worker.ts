import { readFile } from "node:fs/promises";
import { performance } from "node:perf_hooks";
import { parentPort, threadId } from "node:worker_threads";
import type { TextAnalysis } from "../application/text-analysis-executor.ts";
import { calculateTextStatistics } from "../domain/text-statistics.ts";
import type { WorkerReply } from "./worker-pool.ts";

if (parentPort === null) {
  throw new Error("Ten skrypt musi być uruchomiony jako worker");
}

const port = parentPort;

port.on("message", (filePath: string) => {
  void analyze(filePath).then((reply) => {
    port.postMessage(reply);
  });
});

async function analyze(filePath: string): Promise<WorkerReply<TextAnalysis>> {
  try {
    const startedAt = performance.now();
    const text = await readFile(filePath, "utf8");
    const statistics = calculateTextStatistics(text);
    const durationMs = Math.round(performance.now() - startedAt);
    return { ok: true, result: { statistics, threadId, durationMs } };
  } catch (error) {
    return { ok: false, error: error instanceof Error ? error.message : String(error) };
  }
}
