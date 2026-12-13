import { EventEmitter } from "node:events";
import { Worker } from "node:worker_threads";

export type WorkerReply<TResult> =
  { readonly ok: true; readonly result: TResult } | { readonly ok: false; readonly error: string };

interface WorkerPoolEvents {
  taskStarted: [threadId: number];
  taskFinished: [threadId: number];
}

interface QueuedTask<TTask, TResult> {
  readonly task: TTask;
  readonly resolve: (result: TResult) => void;
  readonly reject: (error: Error) => void;
}

export class WorkerPool<TTask, TResult> extends EventEmitter<WorkerPoolEvents> {
  readonly size: number;
  readonly #script: URL;
  readonly #idleWorkers: Worker[] = [];
  readonly #queue: QueuedTask<TTask, TResult>[] = [];
  readonly #running = new Map<Worker, QueuedTask<TTask, TResult>>();
  #closed = false;

  constructor(script: URL, size: number) {
    super();
    this.#script = script;
    this.size = size;
    for (let index = 0; index < size; index++) {
      this.#spawnWorker();
    }
  }

  get activeCount(): number {
    return this.#running.size;
  }

  run(task: TTask): Promise<TResult> {
    if (this.#closed) {
      return Promise.reject(new Error("Pula wątków jest zamknięta"));
    }
    return new Promise((resolve, reject) => {
      this.#queue.push({ task, resolve, reject });
      this.#dispatch();
    });
  }

  async close(): Promise<void> {
    this.#closed = true;
    const closedError = new Error("Pula wątków została zamknięta");
    for (const queued of this.#queue.splice(0)) {
      queued.reject(closedError);
    }
    for (const queued of this.#running.values()) {
      queued.reject(closedError);
    }
    const workers = [...this.#idleWorkers, ...this.#running.keys()];
    this.#idleWorkers.length = 0;
    this.#running.clear();
    await Promise.all(workers.map((worker) => worker.terminate()));
  }

  #spawnWorker(): void {
    const worker = new Worker(this.#script);
    worker.on("message", (reply: WorkerReply<TResult>) => {
      this.#complete(worker, reply);
    });
    worker.on("error", (error: Error) => {
      this.#replace(worker, error);
    });
    this.#idleWorkers.push(worker);
  }

  #dispatch(): void {
    while (this.#idleWorkers.length > 0 && this.#queue.length > 0) {
      const worker = this.#idleWorkers.shift();
      const queued = this.#queue.shift();
      if (worker !== undefined && queued !== undefined) {
        this.#running.set(worker, queued);
        this.emit("taskStarted", worker.threadId);
        worker.postMessage(queued.task);
      }
    }
  }

  #complete(worker: Worker, reply: WorkerReply<TResult>): void {
    const queued = this.#running.get(worker);
    this.#running.delete(worker);
    this.#idleWorkers.push(worker);
    this.emit("taskFinished", worker.threadId);
    if (reply.ok) {
      queued?.resolve(reply.result);
    } else {
      queued?.reject(new Error(reply.error));
    }
    this.#dispatch();
  }

  #replace(worker: Worker, error: Error): void {
    this.#running.get(worker)?.reject(error);
    this.#running.delete(worker);
    const idleIndex = this.#idleWorkers.indexOf(worker);
    if (idleIndex !== -1) {
      this.#idleWorkers.splice(idleIndex, 1);
    }
    if (!this.#closed) {
      this.#spawnWorker();
      this.#dispatch();
    }
  }
}
