export type ErrorCategory = "invalid-input" | "not-found" | "conflict";

export abstract class ApplicationError extends Error {
  abstract readonly category: ErrorCategory;

  constructor(message: string) {
    super(message);
    this.name = new.target.name;
  }
}
