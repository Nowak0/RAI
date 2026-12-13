import { z } from "zod";

export const bookIdParamsSchema = z.object({
  id: z.uuid().describe("Identyfikator książki (UUID)"),
});

export const bookSearchQuerySchema = z.object({
  keyword: z.string().trim().min(1).optional().describe("Słowo kluczowe do wyszukania"),
});

export const bookBodySchema = z.object({
  author: z.string().trim().min(1),
  title: z.string().trim().min(1),
  price: z.number().min(0).optional(),
  publisher: z.string().trim().min(1).optional(),
  keywords: z.array(z.string()).optional(),
});

export const borrowBodySchema = z.object({
  reader: z.string().trim().min(1),
});

export const bookResponseSchema = z
  .object({
    id: z.uuid(),
    author: z.string(),
    title: z.string(),
    price: z.number(),
    publisher: z.string(),
    keywords: z.array(z.string()),
    borrowedBy: z.string().nullable(),
  })
  .meta({ id: "Book" });
