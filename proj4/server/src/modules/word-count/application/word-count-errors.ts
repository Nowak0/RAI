import { ApplicationError } from "../../../shared/errors/application-error.ts";

export class DirectoryNotFoundError extends ApplicationError {
  readonly category = "invalid-input";

  constructor(directory: string) {
    super(`Katalog ${directory} nie istnieje`);
  }
}
