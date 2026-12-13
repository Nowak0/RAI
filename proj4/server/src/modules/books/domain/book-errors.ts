import { ApplicationError } from "../../../shared/errors/application-error.ts";

export class InvalidBookError extends ApplicationError {
  readonly category = "invalid-input";
}

export class InvalidReaderError extends ApplicationError {
  readonly category = "invalid-input";

  constructor() {
    super("Czytelnik musi mieć niepuste imię");
  }
}

export class BookNotFoundError extends ApplicationError {
  readonly category = "not-found";

  constructor(id: string) {
    super(`Brak książki o id ${id}`);
  }
}

export class BookAlreadyBorrowedError extends ApplicationError {
  readonly category = "conflict";

  constructor(id: string, reader: string) {
    super(`Książka ${id} jest już wypożyczona przez: ${reader}`);
  }
}

export class BookNotBorrowedError extends ApplicationError {
  readonly category = "conflict";

  constructor(id: string) {
    super(`Książka ${id} nie jest wypożyczona`);
  }
}
