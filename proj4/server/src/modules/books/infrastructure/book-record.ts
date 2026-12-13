import { z } from "zod";
import { Book } from "../domain/book.ts";

export const bookRecordSchema = z.object({
  id: z.uuid(),
  author: z.string(),
  title: z.string(),
  price: z.number(),
  publisher: z.string(),
  keywords: z.array(z.string()),
  borrowedBy: z.string().nullable(),
});

export type BookRecord = z.infer<typeof bookRecordSchema>;

export const bookRecordMapper = {
  toRecord(book: Book): BookRecord {
    const state = book.toState();
    return {
      id: state.id,
      author: state.author,
      title: state.title,
      price: state.price,
      publisher: state.publisher,
      keywords: state.keywords,
      borrowedBy: state.borrowedBy,
    };
  },

  toBook(record: BookRecord): Book {
    return Book.restore(record);
  },
};
