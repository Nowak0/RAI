import type { BookEvent } from "./modules/books/application/book-events.ts";
import type { WordCountEvent } from "./modules/word-count/application/word-count-events.ts";

export type AppEvent = BookEvent | WordCountEvent;
