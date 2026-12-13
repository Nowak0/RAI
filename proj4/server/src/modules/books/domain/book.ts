import { randomUUID } from "node:crypto";
import {
  BookAlreadyBorrowedError,
  BookNotBorrowedError,
  InvalidBookError,
  InvalidReaderError,
} from "./book-errors.ts";

export interface BookDetails {
  readonly author: string;
  readonly title: string;
  readonly price?: number | undefined;
  readonly publisher?: string | undefined;
  readonly keywords?: readonly string[] | undefined;
}

export interface BookState {
  readonly id: string;
  readonly author: string;
  readonly title: string;
  readonly price: number;
  readonly publisher: string;
  readonly keywords: string[];
  readonly borrowedBy: string | null;
}

type NormalizedDetails = Omit<BookState, "id" | "borrowedBy">;

const defaultPublisher = "unknown";

export function normalizeKeyword(keyword: string): string {
  return keyword.trim().toLowerCase().replaceAll(/\s+/g, "-");
}

export class Book {
  readonly id: string;
  #details: NormalizedDetails;
  #borrowedBy: string | null;

  private constructor(id: string, details: NormalizedDetails, borrowedBy: string | null) {
    this.id = id;
    this.#details = details;
    this.#borrowedBy = borrowedBy;
  }

  static create(details: BookDetails): Book {
    return new Book(randomUUID(), normalizeDetails(details), null);
  }

  static restore(state: BookState): Book {
    return new Book(state.id, normalizeDetails(state), state.borrowedBy);
  }

  get borrowedBy(): string | null {
    return this.#borrowedBy;
  }

  update(details: BookDetails): void {
    this.#details = normalizeDetails(details);
  }

  borrow(reader: string): void {
    const normalizedReader = reader.trim();
    if (normalizedReader === "") {
      throw new InvalidReaderError();
    }
    if (this.#borrowedBy !== null) {
      throw new BookAlreadyBorrowedError(this.id, this.#borrowedBy);
    }
    this.#borrowedBy = normalizedReader;
  }

  return(): void {
    if (this.#borrowedBy === null) {
      throw new BookNotBorrowedError(this.id);
    }
    this.#borrowedBy = null;
  }

  hasKeyword(keyword: string): boolean {
    return this.#details.keywords.includes(normalizeKeyword(keyword));
  }

  toState(): BookState {
    return {
      id: this.id,
      ...this.#details,
      keywords: [...this.#details.keywords],
      borrowedBy: this.#borrowedBy,
    };
  }
}

function normalizeDetails(details: BookDetails): NormalizedDetails {
  const author = details.author.trim();
  const title = details.title.trim();
  const price = details.price ?? 0;
  const publisher = details.publisher?.trim() ?? "";
  if (author === "" || title === "") {
    throw new InvalidBookError("Książka musi mieć autora i tytuł");
  }
  if (!Number.isFinite(price) || price < 0) {
    throw new InvalidBookError("Cena musi być liczbą nieujemną");
  }
  return {
    author,
    title,
    price,
    publisher: publisher === "" ? defaultPublisher : publisher,
    keywords: normalizeKeywords(details.keywords ?? []),
  };
}

function normalizeKeywords(keywords: readonly string[]): string[] {
  const normalized = keywords.map(normalizeKeyword).filter((keyword) => keyword !== "");
  return [...new Set(normalized)];
}
