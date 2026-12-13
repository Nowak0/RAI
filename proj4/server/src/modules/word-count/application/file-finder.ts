export interface FileFinder {
  find(directory: string, pattern: string): Promise<string[]>;
}
