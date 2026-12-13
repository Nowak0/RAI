import type { Book } from "./book.ts";

export interface BookRepository {
  findAll(): Promise<Book[]>;
  findByKeyword(keyword: string): Promise<Book[]>;
  findById(id: string): Promise<Book | undefined>;
  save(book: Book): Promise<void>;
  delete(id: string): Promise<boolean>;
}
