import { EventEmitter } from "node:events";
import type { BusEvent, EventBus, EventHandler } from "./event-bus.ts";

const anyEvent = Symbol("anyEvent");

export class EmitterEventBus<TEvent extends BusEvent> implements EventBus<TEvent> {
  readonly #emitter = new EventEmitter();

  publish(event: TEvent): void {
    const occurredAt = new Date();
    this.#emitter.emit(event.type, event, occurredAt);
    this.#emitter.emit(anyEvent, event, occurredAt);
  }

  subscribe<TType extends TEvent["type"]>(
    type: TType,
    handler: EventHandler<Extract<TEvent, { type: TType }>>,
  ): void {
    this.#emitter.on(type, handler);
  }

  subscribeAll(handler: EventHandler<TEvent>): void {
    this.#emitter.on(anyEvent, handler);
  }
}
