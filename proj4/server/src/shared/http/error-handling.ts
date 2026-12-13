import type { FastifyError, FastifyInstance } from "fastify";
import { hasZodFastifySchemaValidationErrors } from "fastify-type-provider-zod";
import { ApplicationError, type ErrorCategory } from "../errors/application-error.ts";
import { createProblem, type ProblemDetails } from "./problem-details.ts";

const problemContentType = "application/problem+json";

const statusByCategory: Record<ErrorCategory, number> = {
  "invalid-input": 400,
  "not-found": 404,
  conflict: 409,
};

export function registerErrorHandling(app: FastifyInstance): void {
  app.setErrorHandler((error: FastifyError, request, reply) => {
    const problem = toProblem(error, request.url);
    if (problem.status >= 500) {
      request.log.error(error);
    }
    return reply.status(problem.status).type(problemContentType).send(problem);
  });

  app.setNotFoundHandler((request, reply) => {
    const problem = createProblem(404, `Brak zasobu ${request.method} ${request.url}`, request.url);
    return reply.status(404).type(problemContentType).send(problem);
  });
}

function toProblem(error: FastifyError, instance: string): ProblemDetails {
  if (hasZodFastifySchemaValidationErrors(error)) {
    return {
      ...createProblem(400, "Dane żądania nie przeszły walidacji", instance),
      errors: error.validation.map((issue) => ({
        path: `${error.validationContext ?? ""}${issue.instancePath}`,
        message: issue.message ?? "Nieprawidłowa wartość",
      })),
    };
  }
  if (error instanceof ApplicationError) {
    return createProblem(statusByCategory[error.category], error.message, instance);
  }
  if (error.statusCode !== undefined && error.statusCode < 500) {
    return createProblem(error.statusCode, error.message, instance);
  }
  return createProblem(500, "Wystąpił nieoczekiwany błąd", instance);
}
