export interface TextStatistics {
  readonly words: number;
  readonly sentences: number;
}

const wordPattern = /[\p{L}\p{N}]+/gu;
const wordCharacterPattern = /[\p{L}\p{N}]/u;
const decimalSeparatorPattern = /(?<=\p{N})\.(?=\p{N})/gu;
const sentenceTerminatorPattern = /[.!?…]+/u;

export function calculateTextStatistics(text: string): TextStatistics {
  return { words: countWords(text), sentences: countSentences(text) };
}

function countWords(text: string): number {
  return text.match(wordPattern)?.length ?? 0;
}

function countSentences(text: string): number {
  return text
    .replaceAll(decimalSeparatorPattern, "")
    .split(sentenceTerminatorPattern)
    .filter((fragment) => wordCharacterPattern.test(fragment)).length;
}
