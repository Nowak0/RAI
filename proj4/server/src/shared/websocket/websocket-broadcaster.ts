import type { AllEventsSubscriber, BusEvent } from "../events/event-bus.ts";

export interface BroadcastClient {
  readonly readyState: number;
  readonly OPEN: number;
  send(message: string): void;
  on(event: "close", listener: () => void): unknown;
}

export class WebSocketBroadcaster {
  readonly #clients = new Set<BroadcastClient>();

  get clientCount(): number {
    return this.#clients.size;
  }

  connect(socket: BroadcastClient): void {
    this.#clients.add(socket);
    socket.on("close", () => this.#clients.delete(socket));
  }

  subscribeTo(source: AllEventsSubscriber<BusEvent>): void {
    source.subscribeAll((event, occurredAt) => {
      this.#broadcast(
        JSON.stringify({
          type: event.type,
          payload: event.payload,
          occurredAt: occurredAt.toISOString(),
        }),
      );
    });
  }

  #broadcast(message: string): void {
    for (const client of this.#clients) {
      if (client.readyState === client.OPEN) {
        client.send(message);
      }
    }
  }
}
