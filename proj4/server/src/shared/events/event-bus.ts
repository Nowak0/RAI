export interface BusEvent<TType extends string = string, TPayload = unknown> {
  readonly type: TType;
  readonly payload: TPayload;
}

export type EventHandler<TEvent extends BusEvent> = (event: TEvent, occurredAt: Date) => void;

export interface EventPublisher<TEvent extends BusEvent> {
  publish(event: TEvent): void;
}

export interface EventSubscriber<TEvent extends BusEvent> {
  subscribe<TType extends TEvent["type"]>(
    type: TType,
    handler: EventHandler<Extract<TEvent, { type: TType }>>,
  ): void;
}

export interface AllEventsSubscriber<TEvent extends BusEvent> {
  subscribeAll(handler: EventHandler<TEvent>): void;
}

export interface EventBus<TEvent extends BusEvent>
  extends EventPublisher<TEvent>, EventSubscriber<TEvent>, AllEventsSubscriber<TEvent> {}
