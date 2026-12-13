import { glob, stat } from "node:fs/promises";
import { join, relative } from "node:path";
import type { FileFinder } from "../application/file-finder.ts";
import { DirectoryNotFoundError } from "../application/word-count-errors.ts";

export class GlobFileFinder implements FileFinder {
  async find(directory: string, pattern: string): Promise<string[]> {
    await ensureDirectoryExists(directory);
    const files: string[] = [];
    for await (const entry of glob(pattern, { cwd: directory, withFileTypes: true })) {
      if (entry.isFile()) {
        files.push(relative(directory, join(entry.parentPath, entry.name)));
      }
    }
    return files.sort((left, right) => left.localeCompare(right));
  }
}

async function ensureDirectoryExists(directory: string): Promise<void> {
  const stats = await stat(directory).catch(() => undefined);
  if (!stats?.isDirectory()) {
    throw new DirectoryNotFoundError(directory);
  }
}
