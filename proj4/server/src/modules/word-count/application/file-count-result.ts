import type { TextStatistics } from "../domain/text-statistics.ts";

export type FileCountResult =
  | (TextStatistics & { readonly path: string; readonly status: "counted" })
  | { readonly path: string; readonly status: "failed" };
