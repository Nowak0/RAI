import type { FastifyPluginCallbackZod } from "fastify-type-provider-zod";
import { z } from "zod";
import { problemDetailsSchema } from "../../../shared/http/problem-details.ts";
import type { LibraryService } from "../application/library-service.ts";
import {
  bookBodySchema,
  bookIdParamsSchema,
  bookResponseSchema,
  bookSearchQuerySchema,
  borrowBodySchema,
} from "./book-schemas.ts";

const tags = ["Książki"];

export function bookRoutes(library: LibraryService): FastifyPluginCallbackZod {
  return (app, _options, done) => {
    app.get(
      "/books",
      {
        schema: {
          tags,
          summary: "Lista książek, opcjonalnie filtrowana po słowie kluczowym",
          querystring: bookSearchQuerySchema,
          response: { 200: z.array(bookResponseSchema) },
        },
      },
      async (request) => {
        const books = await library.listBooks(request.query.keyword);
        return books.map((book) => book.toState());
      },
    );

    app.get(
      "/books/:id",
      {
        schema: {
          tags,
          summary: "Szczegóły książki",
          params: bookIdParamsSchema,
          response: { 200: bookResponseSchema, 404: problemDetailsSchema },
        },
      },
      async (request) => (await library.getBook(request.params.id)).toState(),
    );

    app.post(
      "/books",
      {
        schema: {
          tags,
          summary: "Dodanie książki",
          body: bookBodySchema,
          response: { 201: bookResponseSchema, 400: problemDetailsSchema },
        },
      },
      async (request, reply) => {
        const book = await library.createBook(request.body);
        return reply.status(201).header("location", `/books/${book.id}`).send(book.toState());
      },
    );

    app.put(
      "/books/:id",
      {
        schema: {
          tags,
          summary: "Zastąpienie danych książki (bez stanu wypożyczenia)",
          params: bookIdParamsSchema,
          body: bookBodySchema,
          response: {
            200: bookResponseSchema,
            400: problemDetailsSchema,
            404: problemDetailsSchema,
          },
        },
      },
      async (request) => (await library.updateBook(request.params.id, request.body)).toState(),
    );

    app.delete(
      "/books/:id",
      {
        schema: {
          tags,
          summary: "Usunięcie książki",
          params: bookIdParamsSchema,
          response: { 204: z.null(), 404: problemDetailsSchema },
        },
      },
      async (request, reply) => {
        await library.deleteBook(request.params.id);
        return reply.status(204).send(null);
      },
    );

    app.post(
      "/books/:id/borrow",
      {
        schema: {
          tags,
          summary: "Wypożyczenie książki",
          params: bookIdParamsSchema,
          body: borrowBodySchema,
          response: {
            200: bookResponseSchema,
            404: problemDetailsSchema,
            409: problemDetailsSchema,
          },
        },
      },
      async (request) =>
        (await library.borrowBook(request.params.id, request.body.reader)).toState(),
    );

    app.post(
      "/books/:id/return",
      {
        schema: {
          tags,
          summary: "Zwrot książki",
          params: bookIdParamsSchema,
          response: {
            200: bookResponseSchema,
            404: problemDetailsSchema,
            409: problemDetailsSchema,
          },
        },
      },
      async (request) => (await library.returnBook(request.params.id)).toState(),
    );

    done();
  };
}
