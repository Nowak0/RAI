import { resolve } from "node:path";
import { Book, type BookDetails } from "../src/modules/books/domain/book.ts";
import { FileBookRepository } from "../src/modules/books/infrastructure/file-book-repository.ts";

const sampleBooks: BookDetails[] = [
  {
    author: "Adam Mickiewicz",
    title: "Pan Tadeusz",
    price: 39.9,
    publisher: "Ossolineum",
    keywords: ["epopeja", "poezja", "klasyka"],
  },
  {
    author: "Bolesław Prus",
    title: "Lalka",
    price: 45,
    publisher: "PIW",
    keywords: ["powieść", "pozytywizm", "klasyka"],
  },
  {
    author: "Henryk Sienkiewicz",
    title: "Quo vadis",
    price: 42.5,
    publisher: "Znak",
    keywords: ["powieść historyczna", "nobel"],
  },
  { author: "Stanisław Lem", title: "Solaris", price: 34.99, keywords: ["science fiction"] },
  {
    author: "Olga Tokarczuk",
    title: "Bieguni",
    price: 49.9,
    publisher: "Wydawnictwo Literackie",
    keywords: ["powieść", "nobel"],
  },
  {
    author: "Andrzej Sapkowski",
    title: "Ostatnie życzenie",
    price: 29.9,
    publisher: "SuperNowa",
    keywords: ["fantasy", "opowiadania"],
  },
  { author: "Wisława Szymborska", title: "Wiersze wybrane", keywords: ["poezja", "nobel"] },
  {
    author: "Robert C. Martin",
    title: "Czysty kod",
    price: 79,
    publisher: "Helion",
    keywords: ["programowanie", "clean code"],
  },
];

const directory = resolve(process.env.BOOKS_DIR ?? "./data/books");
const repository = await FileBookRepository.open(directory);
const existing = await repository.findAll();

if (existing.length > 0) {
  console.log(`Katalog ${directory} zawiera już ${existing.length} książek, pomijam seed.`);
} else {
  await Promise.all(sampleBooks.map((details) => repository.save(Book.create(details))));
  console.log(`Dodano ${sampleBooks.length} książek do ${directory}.`);
}
