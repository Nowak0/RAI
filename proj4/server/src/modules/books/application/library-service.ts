import { KeyedMutex } from "../../../shared/concurrency/keyed-mutex.ts";
import type { EventPublisher } from "../../../shared/events/event-bus.ts";
import { Book, type BookDetails } from "../domain/book.ts";
import { BookNotFoundError } from "../domain/book-errors.ts";
import type { BookRepository } from "../domain/book-repository.ts";
import type { BookEvent } from "./book-events.ts";

export class LibraryService {
  readonly #repository: BookRepository;
  readonly #events: EventPublisher<BookEvent>;
  readonly #bookLocks = new KeyedMutex();

  constructor(repository: BookRepository, events: EventPublisher<BookEvent>) {
    this.#repository = repository;
    this.#events = events;
  }

  listBooks(keyword?: string): Promise<Book[]> {
    return keyword === undefined
      ? this.#repository.findAll()
      : this.#repository.findByKeyword(keyword);
  }

  async getBook(id: string): Promise<Book> {
    const book = await this.#repository.findById(id);
    if (book === undefined) {
      throw new BookNotFoundError(id);
    }
    return book;
  }

  async createBook(details: BookDetails): Promise<Book> {
    const book = Book.create(details);
    await this.#repository.save(book);
    this.#events.publish({ type: "book.created", payload: book.toState() });
    return book;
  }

  updateBook(id: string, details: BookDetails): Promise<Book> {
    return this.#bookLocks.runExclusive(id, async () => {
      const book = await this.getBook(id);
      book.update(details);
      await this.#repository.save(book);
      this.#events.publish({ type: "book.updated", payload: book.toState() });
      return book;
    });
  }

  deleteBook(id: string): Promise<void> {
    return this.#bookLocks.runExclusive(id, async () => {
      const deleted = await this.#repository.delete(id);
      if (!deleted) {
        throw new BookNotFoundError(id);
      }
      this.#events.publish({ type: "book.deleted", payload: { id } });
    });
  }

  borrowBook(id: string, reader: string): Promise<Book> {
    return this.#bookLocks.runExclusive(id, async () => {
      const book = await this.getBook(id);
      book.borrow(reader);
      await this.#repository.save(book);
      this.#events.publish({ type: "book.borrowed", payload: book.toState() });
      return book;
    });
  }

  returnBook(id: string): Promise<Book> {
    return this.#bookLocks.runExclusive(id, async () => {
      const book = await this.getBook(id);
      book.return();
      await this.#repository.save(book);
      this.#events.publish({ type: "book.returned", payload: book.toState() });
      return book;
    });
  }
}
