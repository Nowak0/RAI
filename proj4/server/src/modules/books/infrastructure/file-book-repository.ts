import { randomUUID } from "node:crypto";
import { mkdir, readdir, readFile, rename, unlink, writeFile } from "node:fs/promises";
import { join } from "node:path";
import type { Book } from "../domain/book.ts";
import type { BookRepository } from "../domain/book-repository.ts";
import { bookRecordMapper, bookRecordSchema } from "./book-record.ts";

const recordExtension = ".json";

export class FileBookRepository implements BookRepository {
  readonly #directory: string;

  private constructor(directory: string) {
    this.#directory = directory;
  }

  static async open(directory: string): Promise<FileBookRepository> {
    await mkdir(directory, { recursive: true });
    return new FileBookRepository(directory);
  }

  async findAll(): Promise<Book[]> {
    const fileNames = await readdir(this.#directory);
    const ids = fileNames
      .filter((fileName) => fileName.endsWith(recordExtension))
      .map((fileName) => fileName.slice(0, -recordExtension.length));
    const books = await Promise.all(ids.map((id) => this.findById(id)));
    return books.filter((book) => book !== undefined);
  }

  async findByKeyword(keyword: string): Promise<Book[]> {
    const books = await this.findAll();
    return books.filter((book) => book.hasKeyword(keyword));
  }

  async findById(id: string): Promise<Book | undefined> {
    const content = await readIfExists(this.#pathOf(id));
    if (content === undefined) {
      return undefined;
    }
    return bookRecordMapper.toBook(bookRecordSchema.parse(JSON.parse(content)));
  }

  async save(book: Book): Promise<void> {
    const record = bookRecordMapper.toRecord(book);
    const temporaryPath = join(this.#directory, `.${book.id}.${randomUUID()}.tmp`);
    await writeFile(temporaryPath, JSON.stringify(record, null, 2), "utf8");
    await rename(temporaryPath, this.#pathOf(book.id));
  }

  async delete(id: string): Promise<boolean> {
    try {
      await unlink(this.#pathOf(id));
      return true;
    } catch (error) {
      if (isFileNotFound(error)) {
        return false;
      }
      throw error;
    }
  }

  #pathOf(id: string): string {
    return join(this.#directory, `${id}${recordExtension}`);
  }
}

async function readIfExists(path: string): Promise<string | undefined> {
  try {
    return await readFile(path, "utf8");
  } catch (error) {
    if (isFileNotFound(error)) {
      return undefined;
    }
    throw error;
  }
}

function isFileNotFound(error: unknown): boolean {
  return error instanceof Error && "code" in error && error.code === "ENOENT";
}
