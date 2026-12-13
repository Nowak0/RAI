import { availableParallelism } from "node:os";
import { resolve } from "node:path";
import { z } from "zod";

export interface AppConfig {
  readonly port: number;
  readonly booksDirectory: string;
  readonly workerPoolSize: number;
  readonly logLevel: string;
  readonly prettyLogs: boolean;
}

const emptyAsUndefined = (value: unknown): unknown => (value === "" ? undefined : value);

const environmentSchema = z.object({
  PORT: z.preprocess(emptyAsUndefined, z.coerce.number().int().min(1).max(65535).default(3000)),
  BOOKS_DIR: z.preprocess(emptyAsUndefined, z.string().default("./data/books")),
  WORKER_POOL_SIZE: z.preprocess(
    emptyAsUndefined,
    z.coerce
      .number()
      .int()
      .min(1)
      .default(Math.max(1, availableParallelism() - 1)),
  ),
  LOG_LEVEL: z.preprocess(
    emptyAsUndefined,
    z.enum(["fatal", "error", "warn", "info", "debug", "trace"]).default("info"),
  ),
  NODE_ENV: z.string().optional(),
});

export function loadAppConfig(environment: NodeJS.ProcessEnv): AppConfig {
  const parsed = environmentSchema.parse(environment);
  return {
    port: parsed.PORT,
    booksDirectory: resolve(parsed.BOOKS_DIR),
    workerPoolSize: parsed.WORKER_POOL_SIZE,
    logLevel: parsed.LOG_LEVEL,
    prettyLogs: parsed.NODE_ENV !== "production",
  };
}
