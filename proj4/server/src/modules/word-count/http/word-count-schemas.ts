import { z } from "zod";

export const wordCountQuerySchema = z.object({
  directory: z.string().min(1).describe("Katalog na serwerze (ścieżka bezwzględna lub względna)"),
  pattern: z.string().min(1).default("**/*.txt").describe("Wzorzec glob, np. **/*.txt"),
  mode: z
    .enum(["parallel", "blocking"])
    .default("parallel")
    .describe("parallel: pula wątków, blocking: główny wątek (demonstracja problemu)"),
});
