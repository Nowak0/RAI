import { z } from "zod";

export const problemDetailsSchema = z
  .object({
    type: z.string(),
    title: z.string(),
    status: z.number().int(),
    detail: z.string(),
    instance: z.string(),
    errors: z.array(z.object({ path: z.string(), message: z.string() })).optional(),
  })
  .meta({ id: "ProblemDetails" });

export type ProblemDetails = z.infer<typeof problemDetailsSchema>;

const titles = new Map<number, string>([
  [400, "Nieprawidłowe żądanie"],
  [404, "Nie znaleziono"],
  [409, "Konflikt"],
  [500, "Wewnętrzny błąd serwera"],
]);

export function createProblem(status: number, detail: string, instance: string): ProblemDetails {
  return {
    type: "about:blank",
    title: titles.get(status) ?? "Błąd",
    status,
    detail,
    instance,
  };
}
