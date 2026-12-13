import swagger from "@fastify/swagger";
import swaggerUi from "@fastify/swagger-ui";
import websocket from "@fastify/websocket";
import Fastify, { type FastifyServerOptions } from "fastify";
import {
  jsonSchemaTransform,
  jsonSchemaTransformObject,
  serializerCompiler,
  validatorCompiler,
  type ZodTypeProvider,
} from "fastify-type-provider-zod";
import type { AppEvent } from "./app-events.ts";
import type { AppConfig } from "./config/app-config.ts";
import { LibraryService } from "./modules/books/application/library-service.ts";
import { bookRoutes } from "./modules/books/http/book-routes.ts";
import { FileBookRepository } from "./modules/books/infrastructure/file-book-repository.ts";
import type { TextAnalysis } from "./modules/word-count/application/text-analysis-executor.ts";
import { WordCountJobLogger } from "./modules/word-count/application/word-count-job-logger.ts";
import { WordCountService } from "./modules/word-count/application/word-count-service.ts";
import { wordCountRoutes } from "./modules/word-count/http/word-count-routes.ts";
import { BlockingExecutor } from "./modules/word-count/infrastructure/blocking-executor.ts";
import { GlobFileFinder } from "./modules/word-count/infrastructure/glob-file-finder.ts";
import { WorkerPool } from "./modules/word-count/infrastructure/worker-pool.ts";
import { logWorkerPoolActivity } from "./modules/word-count/infrastructure/worker-pool-activity-logger.ts";
import {
  textAnalysisWorkerScript,
  WorkerPoolExecutor,
} from "./modules/word-count/infrastructure/worker-pool-executor.ts";
import { EmitterEventBus } from "./shared/events/emitter-event-bus.ts";
import { registerErrorHandling } from "./shared/http/error-handling.ts";
import { healthRoutes } from "./shared/http/health-routes.ts";
import { WebSocketBroadcaster } from "./shared/websocket/websocket-broadcaster.ts";
import { webSocketRoutes } from "./shared/websocket/websocket-routes.ts";

export async function buildApp(config: AppConfig) {
  const app = Fastify({ logger: loggerOptions(config) }).withTypeProvider<ZodTypeProvider>();
  app.setValidatorCompiler(validatorCompiler);
  app.setSerializerCompiler(serializerCompiler);
  registerErrorHandling(app);

  await app.register(swagger, {
    openapi: {
      info: {
        title: "Projekt 4 – biblioteka i zliczanie słów",
        description: "CRUD książek (Z1) oraz zliczanie słów i zdań w plikach (Z2)",
        version: "1.0.0",
      },
    },
    transform: jsonSchemaTransform,
    transformObject: jsonSchemaTransformObject,
  });
  await app.register(swaggerUi, { routePrefix: "/docs" });
  await app.register(websocket);

  const eventBus = new EmitterEventBus<AppEvent>();
  const broadcaster = new WebSocketBroadcaster();
  broadcaster.subscribeTo(eventBus);
  new WordCountJobLogger(app.log).subscribeTo(eventBus);

  const library = new LibraryService(
    await FileBookRepository.open(config.booksDirectory),
    eventBus,
  );

  const workerPool = new WorkerPool<string, TextAnalysis>(
    textAnalysisWorkerScript,
    config.workerPoolSize,
  );
  logWorkerPoolActivity(workerPool, app.log);
  app.addHook("onClose", () => workerPool.close());

  const wordCount = new WordCountService(
    new GlobFileFinder(),
    { parallel: new WorkerPoolExecutor(workerPool), blocking: new BlockingExecutor() },
    eventBus,
  );

  await app.register(healthRoutes);
  await app.register(bookRoutes(library));
  await app.register(wordCountRoutes(wordCount));
  await app.register(webSocketRoutes(broadcaster));

  return app;
}

function loggerOptions(config: AppConfig): NonNullable<FastifyServerOptions["logger"]> {
  if (!config.prettyLogs) {
    return { level: config.logLevel };
  }
  return {
    level: config.logLevel,
    transport: {
      target: "pino-pretty",
      options: { translateTime: "HH:MM:ss", ignore: "pid,hostname,reqId" },
    },
  };
}
