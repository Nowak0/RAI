import type { FastifyBaseLogger } from "fastify";
import type { WorkerPool } from "./worker-pool.ts";

export function logWorkerPoolActivity<TTask, TResult>(
  pool: WorkerPool<TTask, TResult>,
  logger: FastifyBaseLogger,
): void {
  pool.on("taskStarted", (threadId) => {
    logger.debug(`Wątek #${threadId} przyjął zadanie (zajęte ${pool.activeCount}/${pool.size})`);
  });
  pool.on("taskFinished", (threadId) => {
    logger.debug(`Wątek #${threadId} skończył zadanie (zajęte ${pool.activeCount}/${pool.size})`);
  });
}
