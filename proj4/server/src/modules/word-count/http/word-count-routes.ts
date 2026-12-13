import type { FastifyPluginCallbackZod } from "fastify-type-provider-zod";
import { z } from "zod";
import { problemDetailsSchema } from "../../../shared/http/problem-details.ts";
import { formatWordCountReport } from "../application/word-count-report.ts";
import type { WordCountService } from "../application/word-count-service.ts";
import { wordCountQuerySchema } from "./word-count-schemas.ts";

export function wordCountRoutes(service: WordCountService): FastifyPluginCallbackZod {
  return (app, _options, done) => {
    app.get(
      "/word-count",
      {
        schema: {
          tags: ["Zliczanie słów"],
          summary: "Liczba słów i zdań w plikach pasujących do wzorca",
          querystring: wordCountQuerySchema,
          produces: ["text/plain"],
          response: {
            200: z
              .string()
              .describe(
                "Wiersze: nazwa pliku - liczba słów - liczba zdań albo nazwa pliku - błąd: nie udało się przetworzyć pliku",
              ),
            400: problemDetailsSchema,
          },
        },
      },
      async (request, reply) => {
        const results = await service.count(request.query);
        return reply.type("text/plain; charset=utf-8").send(formatWordCountReport(results));
      },
    );
    done();
  };
}
