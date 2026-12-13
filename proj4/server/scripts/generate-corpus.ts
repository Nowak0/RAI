import { mkdir, writeFile } from "node:fs/promises";
import { join, resolve } from "node:path";
import { parseArgs } from "node:util";

const { values } = parseArgs({
  options: {
    out: { type: "string", default: "./data/corpus" },
    files: { type: "string", default: "24" },
    "size-mb": { type: "string", default: "4" },
  },
});

const outputDirectory = resolve(values.out);
const fileCount = Number(values.files);
const targetBytes = Number(values["size-mb"]) * 1024 * 1024;
const chapterCount = 3;

const words = [
  "książka",
  "biblioteka",
  "czytelnik",
  "rozdział",
  "historia",
  "miasto",
  "rzeka",
  "zamek",
  "król",
  "wiatr",
  "noc",
  "dzień",
  "droga",
  "las",
  "morze",
  "góry",
  "serce",
  "pamięć",
  "list",
  "okno",
  "drzwi",
  "ogród",
  "zegar",
  "światło",
  "cień",
  "deszcz",
  "słońce",
  "ptak",
  "pisze",
  "czyta",
  "widzi",
  "wraca",
  "milczy",
  "śpiewa",
  "biegnie",
  "czeka",
  "pamięta",
  "stary",
  "nowy",
  "cichy",
  "jasny",
  "ciemny",
  "długi",
  "krótki",
  "zielony",
  "złoty",
  "bardzo",
  "nagle",
  "zawsze",
  "nigdy",
  "dzisiaj",
  "wczoraj",
  "jutro",
  "tutaj",
  "tam",
  "i",
  "a",
  "ale",
  "lecz",
  "oraz",
  "w",
  "na",
  "pod",
  "nad",
  "przy",
  "za",
  "przed",
  "o",
];
const numbers = ["3.14", "12.05.2024", "1410", "2.5", "100", "7"];
const terminators = [".", ".", ".", ".", "!", "?", "…", "...", "?!"];

let seed = 20241207;
function random(): number {
  seed = (seed * 1103515245 + 12345) % 2147483648;
  return seed / 2147483648;
}

function pick<T>(items: readonly T[]): T {
  return items[Math.floor(random() * items.length)] as T;
}

function sentence(): string {
  const length = 4 + Math.floor(random() * 14);
  const parts = Array.from({ length }, () => (random() < 0.04 ? pick(numbers) : pick(words)));
  const text = parts.join(" ");
  return text.charAt(0).toUpperCase() + text.slice(1) + pick(terminators);
}

function document(bytes: number): string {
  const paragraphs: string[] = [];
  let size = 0;
  while (size < bytes) {
    const paragraph = Array.from({ length: 3 + Math.floor(random() * 6) }, sentence).join(" ");
    paragraphs.push(paragraph);
    size += Buffer.byteLength(paragraph) + 2;
  }
  return paragraphs.join("\n\n");
}

for (let chapter = 1; chapter <= chapterCount; chapter++) {
  await mkdir(join(outputDirectory, `rozdzial-${chapter}`), { recursive: true });
}

await Promise.all(
  Array.from({ length: fileCount }, (_, index) => {
    const chapter = (index % chapterCount) + 1;
    const fileName = `tekst-${String(index + 1).padStart(2, "0")}.txt`;
    return writeFile(join(outputDirectory, `rozdzial-${chapter}`, fileName), document(targetBytes));
  }),
);

await writeFile(join(outputDirectory, "notatka.md"), "To nie jest plik .txt. Wzorzec go pominie.");
await writeFile(
  join(outputDirectory, "wstep.txt"),
  "Krótki wstęp. Sprawdzamy czy działa. pozdrawiam.",
);

console.log(
  `Wygenerowano ${fileCount + 2} plików (${values["size-mb"]} MB każdy duży) w ${outputDirectory}.`,
);
