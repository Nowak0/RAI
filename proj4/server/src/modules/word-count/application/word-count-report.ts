import type { FileCountResult } from "./file-count-result.ts";

export function formatWordCountReport(results: readonly FileCountResult[]): string {
  return results.map(formatLine).join("\n");
}

function formatLine(result: FileCountResult): string {
  return result.status === "counted"
    ? `${result.path} - ${result.words} słów - ${result.sentences} zdań`
    : `${result.path} - błąd: nie udało się przetworzyć pliku`;
}
