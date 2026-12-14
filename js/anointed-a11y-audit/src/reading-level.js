// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Counts syllables and scores a piece of text on the Flesch-Kincaid grade, so a test can prove the plain-language text
 * stays at about grade 8 and a later edit cannot push it back to jargon. It mirrors ReadingLevel in
 * AnointedAutomation.A11yAudit, with the same formula, so both stacks grade the same words the same way.
 */

const WORDS_PER_SENTENCE_WEIGHT = 0.39;
const SYLLABLES_PER_WORD_WEIGHT = 11.8;
const CONSTANT = 15.59;
const LETTER_OR_DIGIT = /[\p{L}\p{N}]/u;
const VOWELS = new Set(["a", "e", "i", "o", "u", "y"]);

/**
 * Counts the syllables of one word: every group of a e i o u y counts as one, then one is taken away when the word
 * ends in a silent e (but not in le, which is spoken) and more than one group was found. Every word counts at least
 * one syllable, so "24" counts 1.
 * @param {string} word The word to count.
 * @returns {number} The syllable count, at least 1.
 */
export function countSyllables(word) {
  if (typeof word !== "string" || word.trim() === "") {
    throw new TypeError("A syllable count needs a word.");
  }

  const lower = word.toLowerCase();
  let groups = 0;
  let inGroup = false;
  for (const character of lower) {
    if (VOWELS.has(character)) {
      if (!inGroup) {
        groups++;
        inGroup = true;
      }
    } else {
      inGroup = false;
    }
  }

  if (groups > 1 && lower.endsWith("e") && !lower.endsWith("le")) {
    groups--;
  }
  return groups < 1 ? 1 : groups;
}

/**
 * Scores text on the Flesch-Kincaid grade: 0.39 x (words / sentences) + 11.8 x (syllables / words) - 15.59.
 * @param {string} text The text to score. Blank scores 0.
 * @returns {number} The grade, where 8 means about the eighth school year.
 */
export function fleschKincaidGrade(text) {
  if (typeof text !== "string") {
    throw new TypeError("A reading level needs the text to score.");
  }

  const words = countWords(text);
  if (words === 0) {
    return 0;
  }

  const sentences = countSentences(text);
  let syllables = 0;
  for (const word of splitWords(text)) {
    syllables += countSyllables(word);
  }

  const averageWordsPerSentence = words / sentences;
  const averageSyllablesPerWord = syllables / words;
  return (WORDS_PER_SENTENCE_WEIGHT * averageWordsPerSentence)
    + (SYLLABLES_PER_WORD_WEIGHT * averageSyllablesPerWord)
    - CONSTANT;
}

/**
 * Counts the words of a text, where a word is a run of letters or digits.
 * @param {string} text The text to read.
 * @returns {number} The word count; 0 for blank text.
 */
export function countWords(text) {
  if (typeof text !== "string") {
    throw new TypeError("A word count needs the text to read.");
  }

  const parts = text.split(/[^\p{L}\p{N}]+/u);
  let count = 0;
  for (const part of parts) {
    if (part !== "" && LETTER_OR_DIGIT.test(part)) {
      count++;
    }
  }
  return count;
}

/** Counts the sentences of a text, where each ., ! or ? ends one, and never returns less than 1. */
function countSentences(text) {
  let count = 0;
  for (const character of text) {
    if (character === "." || character === "!" || character === "?") {
      count++;
    }
  }
  return count < 1 ? 1 : count;
}

/** Splits the words of a text on every character that is not a letter or a digit. */
function splitWords(text) {
  return text.split(/[^\p{L}\p{N}]+/u).filter((part) => part !== "" && LETTER_OR_DIGIT.test(part));
}
