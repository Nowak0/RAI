import type { BusEvent } from "../../../shared/events/event-bus.ts";
import type { BookState } from "../domain/book.ts";

export type BookEvent =
  | BusEvent<"book.created", BookState>
  | BusEvent<"book.updated", BookState>
  | BusEvent<"book.deleted", { readonly id: string }>
  | BusEvent<"book.borrowed", BookState>
  | BusEvent<"book.returned", BookState>;
