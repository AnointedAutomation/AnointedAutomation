// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/en/KStemmer.java
// (Apache-2.0; KStem algorithm Copyright 2003 Center for Intelligent Information Retrieval, University of
// Massachusetts, Amherst, BSD-style license reproduced in NOTICE.md). Translated from Java to C#: the
// CharArrayMap dictionary became a Dictionary with a span alternate lookup and OpenStringBuilder became
// KStemBuffer. The original tables are preserved. Traversal is split into ordered stages.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Analysis
{
/// <summary>The Krovetz (KStem) English stemmer: dictionary-checked inflectional and derivational
/// stemming that only produces real words. Input must already be lowercase ASCII.</summary>
public sealed class KStemmer
{
  private const int MaxWordLen = 50;

  private static readonly char[] ation = "ation".ToCharArray();

  private static readonly string[][] countryNationality = {
    new[] { "afghan", "afghanistan" },
    new[] { "african", "africa" },
    new[] { "albanian", "albania" },
    new[] { "algerian", "algeria" },
    new[] { "american", "america" },
    new[] { "andorran", "andorra" },
    new[] { "angolan", "angola" },
    new[] { "arabian", "arabia" },
    new[] { "argentine", "argentina" },
    new[] { "armenian", "armenia" },
    new[] { "asian", "asia" },
    new[] { "australian", "australia" },
    new[] { "austrian", "austria" },
    new[] { "azerbaijani", "azerbaijan" },
    new[] { "azeri", "azerbaijan" },
    new[] { "bangladeshi", "bangladesh" },
    new[] { "belgian", "belgium" },
    new[] { "bermudan", "bermuda" },
    new[] { "bolivian", "bolivia" },
    new[] { "bosnian", "bosnia" },
    new[] { "botswanan", "botswana" },
    new[] { "brazilian", "brazil" },
    new[] { "british", "britain" },
    new[] { "bulgarian", "bulgaria" },
    new[] { "burmese", "burma" },
    new[] { "californian", "california" },
    new[] { "cambodian", "cambodia" },
    new[] { "canadian", "canada" },
    new[] { "chadian", "chad" },
    new[] { "chilean", "chile" },
    new[] { "chinese", "china" },
    new[] { "colombian", "colombia" },
    new[] { "croat", "croatia" },
    new[] { "croatian", "croatia" },
    new[] { "cuban", "cuba" },
    new[] { "cypriot", "cyprus" },
    new[] { "czechoslovakian", "czechoslovakia" },
    new[] { "danish", "denmark" },
    new[] { "egyptian", "egypt" },
    new[] { "equadorian", "equador" },
    new[] { "eritrean", "eritrea" },
    new[] { "estonian", "estonia" },
    new[] { "ethiopian", "ethiopia" },
    new[] { "european", "europe" },
    new[] { "fijian", "fiji" },
    new[] { "filipino", "philippines" },
    new[] { "finnish", "finland" },
    new[] { "french", "france" },
    new[] { "gambian", "gambia" },
    new[] { "georgian", "georgia" },
    new[] { "german", "germany" },
    new[] { "ghanian", "ghana" },
    new[] { "greek", "greece" },
    new[] { "grenadan", "grenada" },
    new[] { "guamian", "guam" },
    new[] { "guatemalan", "guatemala" },
    new[] { "guinean", "guinea" },
    new[] { "guyanan", "guyana" },
    new[] { "haitian", "haiti" },
    new[] { "hawaiian", "hawaii" },
    new[] { "holland", "dutch" },
    new[] { "honduran", "honduras" },
    new[] { "hungarian", "hungary" },
    new[] { "icelandic", "iceland" },
    new[] { "indonesian", "indonesia" },
    new[] { "iranian", "iran" },
    new[] { "iraqi", "iraq" },
    new[] { "iraqui", "iraq" },
    new[] { "irish", "ireland" },
    new[] { "israeli", "israel" },
    new[] { "italian", "italy" },
    new[] { "jamaican", "jamaica" },
    new[] { "japanese", "japan" },
    new[] { "jordanian", "jordan" },
    new[] { "kampuchean", "cambodia" },
    new[] { "kenyan", "kenya" },
    new[] { "korean", "korea" },
    new[] { "kuwaiti", "kuwait" },
    new[] { "lankan", "lanka" },
    new[] { "laotian", "laos" },
    new[] { "latvian", "latvia" },
    new[] { "lebanese", "lebanon" },
    new[] { "liberian", "liberia" },
    new[] { "libyan", "libya" },
    new[] { "lithuanian", "lithuania" },
    new[] { "macedonian", "macedonia" },
    new[] { "madagascan", "madagascar" },
    new[] { "malaysian", "malaysia" },
    new[] { "maltese", "malta" },
    new[] { "mauritanian", "mauritania" },
    new[] { "mexican", "mexico" },
    new[] { "micronesian", "micronesia" },
    new[] { "moldovan", "moldova" },
    new[] { "monacan", "monaco" },
    new[] { "mongolian", "mongolia" },
    new[] { "montenegran", "montenegro" },
    new[] { "moroccan", "morocco" },
    new[] { "myanmar", "burma" },
    new[] { "namibian", "namibia" },
    new[] { "nepalese", "nepal" },
    // new[] { "netherlands", "dutch" },
    new[] { "nicaraguan", "nicaragua" },
    new[] { "nigerian", "nigeria" },
    new[] { "norwegian", "norway" },
    new[] { "omani", "oman" },
    new[] { "pakistani", "pakistan" },
    new[] { "panamanian", "panama" },
    new[] { "papuan", "papua" },
    new[] { "paraguayan", "paraguay" },
    new[] { "peruvian", "peru" },
    new[] { "portuguese", "portugal" },
    new[] { "romanian", "romania" },
    new[] { "rumania", "romania" },
    new[] { "rumanian", "romania" },
    new[] { "russian", "russia" },
    new[] { "rwandan", "rwanda" },
    new[] { "samoan", "samoa" },
    new[] { "scottish", "scotland" },
    new[] { "serb", "serbia" },
    new[] { "serbian", "serbia" },
    new[] { "siam", "thailand" },
    new[] { "siamese", "thailand" },
    new[] { "slovakia", "slovak" },
    new[] { "slovakian", "slovak" },
    new[] { "slovenian", "slovenia" },
    new[] { "somali", "somalia" },
    new[] { "somalian", "somalia" },
    new[] { "spanish", "spain" },
    new[] { "swedish", "sweden" },
    new[] { "swiss", "switzerland" },
    new[] { "syrian", "syria" },
    new[] { "taiwanese", "taiwan" },
    new[] { "tanzanian", "tanzania" },
    new[] { "texan", "texas" },
    new[] { "thai", "thailand" },
    new[] { "tunisian", "tunisia" },
    new[] { "turkish", "turkey" },
    new[] { "ugandan", "uganda" },
    new[] { "ukrainian", "ukraine" },
    new[] { "uruguayan", "uruguay" },
    new[] { "uzbek", "uzbekistan" },
    new[] { "venezuelan", "venezuela" },
    new[] { "vietnamese", "viet" },
    new[] { "virginian", "virginia" },
    new[] { "yemeni", "yemen" },
    new[] { "yugoslav", "yugoslavia" },
    new[] { "yugoslavian", "yugoslavia" },
    new[] { "zambian", "zambia" },
    new[] { "zealander", "zealand" },
    new[] { "zimbabwean", "zimbabwe" }
  };

  private static readonly string[][] directConflations = {
    new[] { "aging", "age" },
    new[] { "going", "go" },
    new[] { "goes", "go" },
    new[] { "lying", "lie" },
    new[] { "using", "use" },
    new[] { "owing", "owe" },
    new[] { "suing", "sue" },
    new[] { "dying", "die" },
    new[] { "tying", "tie" },
    new[] { "vying", "vie" },
    new[] { "aged", "age" },
    new[] { "used", "use" },
    new[] { "vied", "vie" },
    new[] { "cued", "cue" },
    new[] { "died", "die" },
    new[] { "eyed", "eye" },
    new[] { "hued", "hue" },
    new[] { "iced", "ice" },
    new[] { "lied", "lie" },
    new[] { "owed", "owe" },
    new[] { "sued", "sue" },
    new[] { "toed", "toe" },
    new[] { "tied", "tie" },
    new[] { "does", "do" },
    new[] { "doing", "do" },
    new[] { "aeronautical", "aeronautics" },
    new[] { "mathematical", "mathematics" },
    new[] { "political", "politics" },
    new[] { "metaphysical", "metaphysics" },
    new[] { "cylindrical", "cylinder" },
    new[] { "nazism", "nazi" },
    new[] { "ambiguity", "ambiguous" },
    new[] { "barbarity", "barbarous" },
    new[] { "credulity", "credulous" },
    new[] { "generosity", "generous" },
    new[] { "spontaneity", "spontaneous" },
    new[] { "unanimity", "unanimous" },
    new[] { "voracity", "voracious" },
    new[] { "fled", "flee" },
    new[] { "miscarriage", "miscarry" }
  };

  private static readonly string[] exceptionWords = {
    "aide",
    "bathe",
    "caste",
    "cute",
    "dame",
    "dime",
    "doge",
    "done",
    "dune",
    "envelope",
    "gage",
    "grille",
    "grippe",
    "lobe",
    "mane",
    "mare",
    "nape",
    "node",
    "pane",
    "pate",
    "plane",
    "pope",
    "programme",
    "quite",
    "ripe",
    "rote",
    "rune",
    "sage",
    "severe",
    "shoppe",
    "sine",
    "slime",
    "snipe",
    "steppe",
    "suite",
    "swinge",
    "tare",
    "tine",
    "tope",
    "tripe",
    "twine"
  };

  private static readonly char[] ication = "ication".ToCharArray();

  private static readonly char[] ition = "ition".ToCharArray();

  private static readonly char[] ization = "ization".ToCharArray();

  private static readonly string[] properNouns = {
    "abrams",
    "achilles",
    "acropolis",
    "adams",
    "agnes",
    "aires",
    "alexander",
    "alexis",
    "alfred",
    "algiers",
    "alps",
    "amadeus",
    "ames",
    "amos",
    "andes",
    "angeles",
    "annapolis",
    "antilles",
    "aquarius",
    "archimedes",
    "arkansas",
    "asher",
    "ashly",
    "athens",
    "atkins",
    "atlantis",
    "avis",
    "bahamas",
    "bangor",
    "barbados",
    "barger",
    "bering",
    "brahms",
    "brandeis",
    "brussels",
    "bruxelles",
    "cairns",
    "camoros",
    "camus",
    "carlos",
    "celts",
    "chalker",
    "charles",
    "cheops",
    "ching",
    "christmas",
    "cocos",
    "collins",
    "columbus",
    "confucius",
    "conners",
    "connolly",
    "copernicus",
    "cramer",
    "cyclops",
    "cygnus",
    "cyprus",
    "dallas",
    "damascus",
    "daniels",
    "davies",
    "davis",
    "decker",
    "denning",
    "dennis",
    "descartes",
    "dickens",
    "doris",
    "douglas",
    "downs",
    "dreyfus",
    "dukakis",
    "dulles",
    "dumfries",
    "ecclesiastes",
    "edwards",
    "emily",
    "erasmus",
    "euphrates",
    "evans",
    "everglades",
    "fairbanks",
    "federales",
    "fisher",
    "fitzsimmons",
    "fleming",
    "forbes",
    "fowler",
    "france",
    "francis",
    "goering",
    "goodling",
    "goths",
    "grenadines",
    "guiness",
    "hades",
    "harding",
    "harris",
    "hastings",
    "hawkes",
    "hawking",
    "hayes",
    "heights",
    "hercules",
    "himalayas",
    "hippocrates",
    "hobbs",
    "holmes",
    "honduras",
    "hopkins",
    "hughes",
    "humphreys",
    "illinois",
    "indianapolis",
    "inverness",
    "iris",
    "iroquois",
    "irving",
    "isaacs",
    "italy",
    "james",
    "jarvis",
    "jeffreys",
    "jesus",
    "jones",
    "josephus",
    "judas",
    "julius",
    "kansas",
    "keynes",
    "kipling",
    "kiwanis",
    "lansing",
    "laos",
    "leeds",
    "levis",
    "leviticus",
    "lewis",
    "louis",
    "maccabees",
    "madras",
    "maimonides",
    "maldive",
    "massachusetts",
    "matthews",
    "mauritius",
    "memphis",
    "mercedes",
    "midas",
    "mingus",
    "minneapolis",
    "mohammed",
    "moines",
    "morris",
    "moses",
    "myers",
    "myknos",
    "nablus",
    "nanjing",
    "nantes",
    "naples",
    "neal",
    "netherlands",
    "nevis",
    "nostradamus",
    "oedipus",
    "olympus",
    "orleans",
    "orly",
    "papas",
    "paris",
    "parker",
    "pauling",
    "peking",
    "pershing",
    "peter",
    "peters",
    "philippines",
    "phineas",
    "pisces",
    "pryor",
    "pythagoras",
    "queens",
    "rabelais",
    "ramses",
    "reynolds",
    "rhesus",
    "rhodes",
    "richards",
    "robins",
    "rodgers",
    "rogers",
    "rubens",
    "sagittarius",
    "seychelles",
    "socrates",
    "texas",
    "thames",
    "thomas",
    "tiberias",
    "tunis",
    "venus",
    "vilnius",
    "wales",
    "warner",
    "wilkins",
    "williams",
    "wyoming",
    "xmas",
    "yonkers",
    "zeus",
    "frances",
    "aarhus",
    "adonis",
    "andrews",
    "angus",
    "antares",
    "aquinas",
    "arcturus",
    "ares",
    "artemis",
    "augustus",
    "ayers",
    "barnabas",
    "barnes",
    "becker",
    "bejing",
    "biggs",
    "billings",
    "boeing",
    "boris",
    "borroughs",
    "briggs",
    "buenos",
    "calais",
    "caracas",
    "cassius",
    "cerberus",
    "ceres",
    "cervantes",
    "chantilly",
    "chartres",
    "chester",
    "connally",
    "conner",
    "coors",
    "cummings",
    "curtis",
    "daedalus",
    "dionysus",
    "dobbs",
    "dolores",
    "edmonds"
  };

  private static readonly string[] supplementDict = {
    "aids",
    "applicator",
    "capacitor",
    "digitize",
    "electromagnet",
    "ellipsoid",
    "exosphere",
    "extensible",
    "ferromagnet",
    "graphics",
    "hydromagnet",
    "polygraph",
    "toroid",
    "superconduct",
    "backscatter",
    "connectionism"
  };

  private static readonly Dictionary<string, DictEntry>.AlternateLookup<ReadOnlySpan<char>> wordLookup =
      InitializeDictHash().GetAlternateLookup<ReadOnlySpan<char>>();
  /***
   * caching off private int maxCacheSize; private CharArrayMap<string> cache =
   * null; private static final string SAME = "SAME"; // use if stemmed form is
   * the same
   ***/

  private readonly KStemBuffer word = new KStemBuffer();

  private int j; /* index of final letter in stem (within word) */

  private int k; /*
                  * INDEX of final letter in word. You must add 1 to k to get
                  * the current length of word. When you want the length of
                  * word, use the method wordLength, which returns (k+1).
                  */

  /* Returns true if the word is found in the dictionary */
  // almost all uses of Lookup() return immediately and are
  // followed by another lookup in the dict. Store the match
  // to avoid this double lookup.
  private DictEntry? matchedEntry = null;

  private string? result;

  /// <summary>Initializes a new instance of the <see cref="KStemmer"/> class.</summary>
  public KStemmer() {}

  /// <summary>True when <paramref name="word"/> is an entry of the KStem dictionary (Lucene's dict_ht lookup).</summary>
  /// <param name="word">The lower case word to look up.</param>
  /// <returns><c>true</c> if the word is in the built-in KStem dictionary.</returns>
  public static bool InDictionary(string word) {
    return !string.IsNullOrEmpty(word) && DictGet(word.AsSpan()) != null;
  }

  /// <summary>The KStem stem of <paramref name="term"/> (the term itself when unchanged).</summary>
  /// <param name="term">The token text to stem.</param>
  /// <returns>The stem of the term, or the term itself when no rule changes it.</returns>
  public string Stem(string term) {
    bool changed = Stem(term.ToCharArray(), term.Length);
    if (!changed) return term;
    return AsString();
  }

  /// <summary>Returns the result of the last stem as a string, assuming the word was changed.</summary>
  /// <returns>The stemmed word.</returns>
  internal string AsString() {
    string? s = GetString();
    if (s != null) return s;
    return word.ToString();
  }

  /// <summary>Stems the text of a token, leaving the result in the stemmer.</summary>
  /// <param name="term">The characters of the token.</param>
  /// <param name="len">The number of characters of <paramref name="term"/> that belong to the token.</param>
  /// <returns><c>true</c> if the word was changed.</returns>
  internal bool Stem(char[] term, int len) {

    result = null;

    k = len - 1;
    if ((k <= 1) || (k >= MaxWordLen - 1)) {
      return false; // don't stem
    }

    // first check the stemmer dictionaries, and avoid using the
    // cache if it's in there.
    DictEntry? entry = DictGet(new ReadOnlySpan<char>(term, 0, len));
    if (entry != null) {
      if (entry.Root != null) {
        result = entry.Root;
        return true;
      }
      return false;
    }

    word.Reset();
    // allocate enough space so that an expansion is never needed
    word.Reserve(len + 10);
    for (int i = 0; i < len; i++) {
      char ch = term[i];
      if (!IsAlpha(ch)) return false; // don't stem
      // don't lowercase... it's a requirement that lowercase filter be
      // used before this stemmer.
      word.UnsafeWrite(ch);
    }

    matchedEntry = null;

    ApplyEndings();

    /*
     * try for a direct mapping (allows for cases like `Italian'->`Italy' and
     * `Italians'->`Italy')
     */
    entry = matchedEntry;
    if (entry != null) {
      result = entry.Root; // may be null, which means that "word" is the stem
    }

    // no entry matched means result is "word"
    return true;
  }

  /// <summary>Insert one ordinal key or report the first duplicate with its source number.</summary>
  /// <param name="dictionary">The dictionary being built.</param>
  /// <param name="word">The word to add.</param>
  /// <param name="entry">The entry stored for the word.</param>
  /// <param name="source">The name of the word list the word came from, used in the duplicate error.</param>
  private static void AddEntry(Dictionary<string, DictEntry> dictionary, string word, DictEntry entry, string source) {
    if (!dictionary.TryAdd(word, entry)) {
      throw new InvalidOperationException("Warning: Entry [" + word + "] already in dictionary " + source);
    }
  }

  /// <summary>Insert each word in source order using the shared dictionary entry.</summary>
  /// <param name="dictionary">The dictionary being built.</param>
  /// <param name="words">The words to add.</param>
  /// <param name="entry">The entry stored for each word.</param>
  /// <param name="source">The name of the word list, used in the duplicate error.</param>
  private static void AddWords(Dictionary<string, DictEntry> dictionary, string[] words, DictEntry entry, string source) {
    foreach (string word in words) {
      AddEntry(dictionary, word, entry, source);
    }
  }

  /*
   * this routine deals with -al endings. Some of the endings from the previous
   * routine are finished up here.
   */
  /// <summary>Handles words ending in "-al", trying the bare root, an undoubled consonant and the "-e" and "-um" forms.</summary>
  private void AlEndings() {
    int old_k = k;

    if (word.Length < 4) return;
    if (EndsIn('a', 'l')) {
      word.SetLength(j + 1);
      k = j;
      if (Lookup()) /* try just removing the -al */ return;

      if (DoubleC(j)) {
        /* allow for a doubled consonant */
        word.SetLength(j);
        k = j - 1;
        if (Lookup()) return;
        word.UnsafeWrite(word.CharAt(j - 1));
      }

      word.SetLength(j + 1);
      word.UnsafeWrite('e'); /* try removing the -al and adding -e */
      k = j + 1;
      if (Lookup()) return;

      word.SetLength(j + 1);
      word.Append("um"); /* try converting -al to -um */
      /* (e.g., optimal - > optimum ) */
      k = j + 2;
      if (Lookup()) return;

      word.SetLength(j + 1);
      word.Append("al"); /* restore the ending to the way it was */
      k = old_k;

      RefineAlEnding(old_k);
    }
  }

  /// <summary>Try derivational suffixes up to and including the -al rule.</summary>
  private void ApplyDerivations() {
    ItyEndings();
    if (Matched()) return;
    NessEndings();
    if (Matched()) return;
    IonEndings();
    if (Matched()) return;
    ErAndOrEndings();
    if (Matched()) return;
    LyEndings();
    if (Matched()) return;
    AlEndings();
  }

  // Stop at the first dictionary match. Suffix operations can change the buffer
  // even when they do not match, so the sequence is significant.
  /// <summary>Apply suffix rules in dictionary precedence order until a match is cached.</summary>
  private void ApplyEndings() {
    ApplyInflections();
    if (Matched()) return;
    ApplyDerivations();
    if (Matched()) return;

    // WordInDict updates the cached match. The original algorithm always
    // examines -ive immediately after that lookup, before testing Matched.
    WordInDict();
    IveEndings();
    if (Matched()) return;
    IzeEndings();
    if (Matched()) return;
    MentEndings();
    if (Matched()) return;
    BleEndings();
    if (Matched()) return;
    IsmEndings();
    if (Matched()) return;
    IcEndings();
    if (Matched()) return;
    NcyEndings();
    if (Matched()) return;
    NceEndings();
  }

  /// <summary>Try plural, past-tense and aspect rules in order.</summary>
  private void ApplyInflections() {
    Plural();
    if (Matched()) return;
    PastTense();
    if (Matched()) return;
    Aspect();
  }

  /* handle `-ing' endings */
  /// <summary>Handles words ending in "-ing", keeping or restoring a final "e" where the dictionary or the consonant pattern calls for it.</summary>
  private void Aspect() {
    /*
     * handle short words (aging -> age) via a direct mapping. This prevents
     * (thing -> the) in the version of this routine that ignores inflectional
     * variants that are mentioned in the dictionary (when the root is also
     * present)
     */

    if (word.Length <= 5) return;

    /* the vowelinstem() is necessary so we don't stem acronyms */
    if (EndsIn('i', 'n', 'g') && VowelInStem()) {

      /* try adding an `e' to the stem and check against the dictionary */
      word.SetCharAt(j + 1, 'e');
      word.SetLength(j + 2);
      k = j + 1;

      if (IsDictionaryRoot()) return;

      /* adding on the `e' didn't work, so remove it */
      word.SetLength(k);
      k--; /* note that `ing' has also been removed */

      if (Lookup()) return;

      /* if I can remove a doubled consonant and get a word, then do so */
      if (DoubleC(k)) {
        ResolveDoubledConsonant();
        return;
      }

      RestoreAspectEnding();
    }
  }

  /* handle -able and -ible */
  /// <summary>Handles words ending in "-able" or "-ible", trying the bare root, an undoubled consonant and the "-e" and "-ate" forms.</summary>
  private void BleEndings() {
    int old_k = k;
    char word_char;

    if (EndsIn('b', 'l', 'e')) {
      if (!((word.CharAt(j) == 'a') || (word.CharAt(j) == 'i'))) return;
      word_char = word.CharAt(j);
      word.SetLength(j); /* try just removing the ending */
      k = j - 1;
      if (Lookup()) return;
      if (DoubleC(k)) {
        /* allow for a doubled consonant */
        word.SetLength(k);
        k--;
        if (Lookup()) return;
        k++;
        word.UnsafeWrite(word.CharAt(k - 1));
      }
      word.SetLength(j);
      word.UnsafeWrite('e'); /* try removing -a/ible and adding -e */
      k = j;
      if (Lookup()) return;
      word.SetLength(j);
      word.Append("ate"); /* try removing -able and adding -ate */
      /* (e.g., compensable/compensate) */
      k = j + 2;
      if (Lookup()) return;
      word.SetLength(j);
      word.UnsafeWrite(word_char); /* restore the original values */
      word.Append("ble");
      k = old_k;
      // nolookup()
    }
  }

  /// <summary>Looks up a word in the KStem dictionary.</summary>
  /// <param name="key">The word to look up.</param>
  /// <returns>The entry for the word, or <c>null</c> when the word is not listed.</returns>
  private static DictEntry? DictGet(ReadOnlySpan<char> key) {
    DictEntry? found;
    return wordLookup.TryGetValue(key, out found) ? found : null;
  }

  /* return TRUE if word ends with a double consonant */
  /// <summary>Tests for a double consonant ending at a position.</summary>
  /// <param name="i">The index of the second character of the pair.</param>
  /// <returns><c>true</c> if the characters at <paramref name="i"/> and the one before are the same consonant.</returns>
  private bool DoubleC(int i) {
    if (i < 1) return false;

    if (word.CharAt(i) != word.CharAt(i - 1)) return false;
    return (IsCons(i));
  }

  /// <summary>Tests whether the word ends with a suffix and, if so, marks where the stem before it ends.</summary>
  /// <param name="s">The suffix characters.</param>
  /// <returns><c>true</c> if the word ends with the suffix.</returns>
  private bool EndsIn(char[] s) {
    if (s.Length > k) return false;

    int r = word.Length - s.Length; /* length of word before this suffix */
    j = k;
    for (int r1 = r, i = 0; i < s.Length; i++, r1++) {
      if (s[i] != word.CharAt(r1)) return false;
    }
    j = r - 1; /* index of the character BEFORE the posfix */
    return true;
  }

  /// <summary>Tests for a two character suffix and, if present, marks where the stem before it ends.</summary>
  /// <param name="a">The second to last character of the suffix.</param>
  /// <param name="b">The last character of the suffix.</param>
  /// <returns><c>true</c> if the word ends with the two characters.</returns>
  private bool EndsIn(char a, char b) {
    if (2 > k) return false;
    // check left to right since the endings have often already matched
    if (word.CharAt(k - 1) == a && word.CharAt(k) == b) {
      j = k - 2;
      return true;
    }
    return false;
  }

  /// <summary>Tests for a three character suffix and, if present, marks where the stem before it ends.</summary>
  /// <param name="a">The first character of the suffix.</param>
  /// <param name="b">The second character of the suffix.</param>
  /// <param name="c">The last character of the suffix.</param>
  /// <returns><c>true</c> if the word ends with the three characters.</returns>
  private bool EndsIn(char a, char b, char c) {
    if (3 > k) return false;
    if (word.CharAt(k - 2) == a && word.CharAt(k - 1) == b && word.CharAt(k) == c) {
      j = k - 3;
      return true;
    }
    return false;
  }

  /// <summary>Tests for a four character suffix and, if present, marks where the stem before it ends.</summary>
  /// <param name="a">The first character of the suffix.</param>
  /// <param name="b">The second character of the suffix.</param>
  /// <param name="c">The third character of the suffix.</param>
  /// <param name="d">The last character of the suffix.</param>
  /// <returns><c>true</c> if the word ends with the four characters.</returns>
  private bool EndsIn(char a, char b, char c, char d) {
    if (4 > k) return false;
    if (word.CharAt(k - 3) == a
        && word.CharAt(k - 2) == b
        && word.CharAt(k - 1) == c
        && word.CharAt(k) == d) {
      j = k - 4;
      return true;
    }
    return false;
  }

  /*
   * this routine deals with -er, -or, -ier, and -eer. The -izer ending is
   * always converted to -ize
   */
  /// <summary>Handles the agent endings "-er", "-or", "-ier" and "-eer", including "-izer".</summary>
  private void ErAndOrEndings() {
    int old_k = k;

    if (word.CharAt(k) != 'r') return; // YCS

    char word_char; /* so we can remember if it was -er or -or */

    if (EndsIn('i', 'z', 'e', 'r')) {
      /*
       * -ize is very productive, so accept it
       * as the root
       */
      word.SetLength(j + 4);
      k = j + 3;
      Lookup();
      return;
    }

    if (EndsIn('e', 'r') || EndsIn('o', 'r')) {
      word_char = word.CharAt(j + 1);
      if (DoubleC(j)) {
        word.SetLength(j);
        k = j - 1;
        if (Lookup()) return;
        word.UnsafeWrite(word.CharAt(j - 1)); /* restore the doubled consonant */
      }

      if (TryAgentVariant()) return;

      RestoreAgentEnding(old_k, word_char);
    }
  }

  /// <summary>Gets the text of the stem result.</summary>
  /// <returns>The stemmed word, or <c>null</c> when the word was not changed.</returns>
  private string? GetString() {
    return result;
  }

  /*
   * handle -ic endings. This is fairly straightforward, but this is also the
   * only place we try *expanding* an ending, -ic -> -ical. This is to handle
   * cases like `canonic' -> `canonical'
   */
  /// <summary>Handles words ending in "-ic", trying the "-ical", "-y" and "-e" forms before dropping the ending.</summary>
  private void IcEndings() {
    if (EndsIn('i', 'c')) {
      word.SetLength(j + 3);
      word.Append("al"); /* try converting -ic to -ical */
      k = j + 4;
      if (Lookup()) return;

      word.SetCharAt(j + 1, 'y'); /* try converting -ic to -y */
      word.SetLength(j + 2);
      k = j + 1;
      if (Lookup()) return;

      word.SetCharAt(j + 1, 'e'); /* try converting -ic to -e */
      if (Lookup()) return;

      word.SetLength(j + 1); /* try removing -ic altogether */
      k = j;
      if (Lookup()) return;
      word.Append("ic"); /* restore the original ending */
      k = j + 2;
      // nolookup()
    }
  }

  /// <summary>Builds the KStem dictionary from the exception words, direct conflations, country and nationality names and the headword lists.</summary>
  /// <returns>The dictionary mapping each known word to its entry.</returns>
  private static Dictionary<string, DictEntry> InitializeDictHash() {
    Dictionary<string, DictEntry> dictionary = new Dictionary<string, DictEntry>(StringComparer.Ordinal);
    foreach (string word in exceptionWords) {
      AddEntry(dictionary, word, new DictEntry(word, true), "1");
    }
    foreach (string[] mapping in directConflations) {
      AddEntry(dictionary, mapping[0], new DictEntry(mapping[1], false), "2");
    }
    foreach (string[] mapping in countryNationality) {
      AddEntry(dictionary, mapping[0], new DictEntry(mapping[1], false), "3");
    }

    DictEntry defaultEntry = new DictEntry(null, false);
    AddWords(dictionary, KStemData1.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData2.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData3.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData4.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData5.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData6.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData7.Data, defaultEntry, "4");
    AddWords(dictionary, KStemData8.Data, defaultEntry, "4");
    AddWords(dictionary, supplementDict, defaultEntry, "5");
    AddWords(dictionary, properNouns, defaultEntry, "6");
    return dictionary;
  }

  /* handle some derivational endings */
  /*
   * this routine deals with -ion, -ition, -ation, -ization, and -ication. The
   * -ization ending is always converted to -ize
   */
  /// <summary>Handles words ending in "-ion", including "-ation", "-ition", "-ication" and "-ization".</summary>
  private void IonEndings() {
    int old_k = k;
    if (!EndsIn('i', 'o', 'n')) {
      return;
    }

    if (EndsIn(ization)) {
      /*
       * the -ize ending is very productive, so simply
       * accept it as the root
       */
      word.SetLength(j + 3);
      word.UnsafeWrite('e');
      k = j + 3;
      Lookup();
      return;
    }

    if (TryIonExtension(old_k)) return;

    // The -ion suffix has already been checked.
    j = k - 3; // YCS
    word.SetLength(j + 1);
    word.UnsafeWrite('e');
    k = j + 1;
    if (Lookup()) /* remove -ion and add `e', and check against the dictionary */ return;
    word.SetLength(j + 1);
    k = j;
    if (Lookup()) /* remove -ion, and if it's found, treat that as the root */ return;
    /* restore original values */
    word.SetLength(j + 1);
    word.Append("ion");
    k = old_k;
  }

  /// <summary>Tests for a lower case ASCII letter.</summary>
  /// <param name="ch">The character to test.</param>
  /// <returns><c>true</c> if the character is between "a" and "z".</returns>
  private static bool IsAlpha(char ch) {
    return ch >= 'a' && ch <= 'z'; // terms must be lowercased already
  }

  /// <summary>Tests whether the letter at a position acts as a consonant; "y" does so at the start of the word or after a vowel.</summary>
  /// <param name="index">The position in the word.</param>
  /// <returns><c>true</c> if the letter is a consonant there.</returns>
  private bool IsCons(int index) {
    char ch;

    ch = word.CharAt(index);

    if ((ch == 'a') || (ch == 'e') || (ch == 'i') || (ch == 'o') || (ch == 'u')) return false;
    if ((ch != 'y') || (index == 0)) return true;
    else return (!IsCons(index - 1));
  }

  /// <summary>Tests whether the current word is in the dictionary as a regular entry.</summary>
  /// <returns><c>true</c> if the word is listed and is not an exception.</returns>
  private bool IsDictionaryRoot() {
    DictEntry? entry = WordInDict();
    return entry != null && !entry.exception;
  }

  /* handle -ism */
  /// <summary>Strips the "-ism" ending.</summary>
  private void IsmEndings() {
    if (EndsIn('i', 's', 'm')) {
      /*
       * this is a very productive ending, so just
       * accept it
       */
      word.SetLength(j + 1);
      k = j;
      Lookup();
    }
  }
  /// <summary>Tests whether the letter at a position acts as a vowel.</summary>
  /// <param name="index">The position in the word.</param>
  /// <returns><c>true</c> if the letter is not a consonant there.</returns>
  private bool IsVowel(int index) {
    return !IsCons(index);
  }
  /*
   * this routine deals with -ity endings. It accepts -ability, -ibility, and
   * -ality, even without checking the dictionary because they are so
   * productive. The first two are mapped to -ble, and the -ity is remove for
   * the latter
   */
  /// <summary>Handles words ending in "-ity", including "-ability", "-ibility", "-ivity" and "-ality".</summary>
  private void ItyEndings() {
    int old_k = k;

    if (EndsIn('i', 't', 'y')) {
      word.SetLength(j + 1); /* try just removing -ity */
      k = j;
      if (Lookup()) return;
      word.UnsafeWrite('e'); /* try removing -ity and adding -e */
      k = j + 1;
      if (Lookup()) return;
      word.SetCharAt(j + 1, 'i');
      word.Append("ty");
      k = old_k;
      /*
       * the -ability and -ibility endings are highly productive, so just accept
       * them
       */
      if (StemEndsWith('i', 'l')) {
        word.SetLength(j - 1);
        word.Append("le"); /* convert to -ble */
        k = j;
        Lookup();
        return;
      }

      /* ditto for -ivity */
      if (StemEndsWith('i', 'v')) {
        word.SetLength(j + 1);
        word.UnsafeWrite('e'); /* convert to -ive */
        k = j + 1;
        Lookup();
        return;
      }
      /* ditto for -ality */
      if (StemEndsWith('a', 'l')) {
        word.SetLength(j + 1);
        k = j;
        Lookup();
        return;
      }

      /*
       * if the root isn't in the dictionary, and the variant *is* there, then
       * use the variant. This allows `immunity'->`immune', but prevents
       * `capacity'->`capac'. If neither the variant nor the root form are in
       * the dictionary, then remove the ending as a default
       */

      if (Lookup()) return;

      /* the default is to remove -ity altogether */
      word.SetLength(j + 1);
      k = j;
      // nolookup(), we already did it.
    }
  }
  /*
   * this routine deals with -ive endings. It normalizes some of the -ative
   * endings directly, and also maps some -ive endings to -ion.
   */
  /// <summary>Handles words ending in "-ive", trying the bare root and the "-e", "-ative" and "-ion" forms.</summary>
  private void IveEndings() {
    int old_k = k;

    if (!EndsIn('i', 'v', 'e')) return;
    word.SetLength(j + 1); /* try removing -ive entirely */
    k = j;
    if (Lookup()) return;

    word.UnsafeWrite('e'); /* try removing -ive and adding -e */
    k = j + 1;
    if (Lookup()) return;
    word.SetLength(j + 1);
    word.Append("ive");
    if (StemEndsWith('a', 't')) {
      word.SetCharAt(j - 1, 'e'); /* try removing -ative and adding -e */
      word.SetLength(j); /* (e.g., determinative -> determine) */
      k = j - 1;
      if (Lookup()) return;
      word.SetLength(j - 1); /* try just removing -ative */
      if (Lookup()) return;

      word.Append("ative");
      k = old_k;
    }

    /* try mapping -ive to -ion (e.g., injunctive/injunction) */
    word.SetCharAt(j + 2, 'o');
    word.SetCharAt(j + 3, 'n');
    if (Lookup()) return;

    word.SetCharAt(j + 2, 'v'); /* restore the original values */
    word.SetCharAt(j + 3, 'e');
    k = old_k;
    // nolookup()
  }

  /* this routine deals with -ize endings. */
  /// <summary>Handles words ending in "-ize", trying the bare root, an undoubled consonant and the "-e" form.</summary>
  private void IzeEndings() {
    int old_k = k;

    if (EndsIn('i', 'z', 'e')) {
      word.SetLength(j + 1); /* try removing -ize entirely */
      k = j;
      if (Lookup()) return;
      word.UnsafeWrite('i');

      if (DoubleC(j)) {
        /* allow for a doubled consonant */
        word.SetLength(j);
        k = j - 1;
        if (Lookup()) return;
        word.UnsafeWrite(word.CharAt(j - 1));
      }

      word.SetLength(j + 1);
      word.UnsafeWrite('e'); /* try removing -ize and adding -e */
      k = j + 1;
      if (Lookup()) return;
      word.SetLength(j + 1);
      word.Append("ize");
      k = old_k;
      // nolookup()
    }
  }

  /// <summary>Looks the current word up in the dictionary and remembers the entry found.</summary>
  /// <returns><c>true</c> if the word is in the dictionary.</returns>
  private bool Lookup() {

    matchedEntry = DictGet(word.AsSpan());
    return matchedEntry != null;
  }

  /*
   * this routine deals with -ly endings. The -ally ending is always converted
   * to -al Sometimes this will temporarily leave us with a non-word (e.g.,
   * heuristically maps to heuristical), but then the -al is removed in the next
   * step.
   */
  /// <summary>Handles words ending in "-ly", including "-ally", "-ably" and "-ily".</summary>
  private void LyEndings() {
    int old_k = k;

    if (EndsIn('l', 'y')) {

      word.SetCharAt(j + 2, 'e'); /* try converting -ly to -le */

      if (Lookup()) return;
      word.SetCharAt(j + 2, 'y');

      word.SetLength(j + 1); /* try just removing the -ly */
      k = j;

      if (Lookup()) return;

      if (StemEndsWith('a', 'l')) /*
                                                                              * always
                                                                              * convert
                                                                              * -
                                                                              * ally
                                                                              * to
                                                                              * -
                                                                              * al
                                                                              */ return;
      word.Append("ly");
      k = old_k;

      if (StemEndsWith('a', 'b')) {
        /*
         * always
         * convert
         * -
         * ably
         * to
         * -
         * able
         */
        word.SetCharAt(j + 2, 'e');
        k = j + 2;
        return;
      }

      if (word.CharAt(j) == 'i') {
        /* e.g., militarily -> military */
        word.SetLength(j);
        word.UnsafeWrite('y');
        k = j;
        if (Lookup()) return;
        word.SetLength(j);
        word.Append("ily");
        k = old_k;
      }

      word.SetLength(j + 1); /* the default is to remove -ly */

      k = j;
      // nolookup()... we already tried removing the "ly" variant
    }
  }

  /// <summary>Tells whether an earlier lookup already found the current word.</summary>
  /// <returns><c>true</c> if a dictionary entry is held.</returns>
  private bool Matched() {
    return matchedEntry != null;
  }

  /* this routine deals with -ment endings. */
  /// <summary>Strips the "-ment" ending when what remains is a dictionary word.</summary>
  private void MentEndings() {
    int old_k = k;

    if (EndsIn('m', 'e', 'n', 't')) {
      word.SetLength(j + 1);
      k = j;
      if (Lookup()) return;
      word.Append("ment");
      k = old_k;
      // nolookup
    }
  }

  /* handle -ence and -ance */
  /// <summary>Handles words ending in "-ence" or "-ance", replacing the ending with "e" or removing it.</summary>
  private void NceEndings() {
    int old_k = k;
    char word_char;

    if (EndsIn('n', 'c', 'e')) {
      word_char = word.CharAt(j);
      if (!((word_char == 'e') || (word_char == 'a'))) return;
      word.SetLength(j);
      word.UnsafeWrite('e'); /* try converting -e/ance to -e (adherance/adhere) */
      k = j;
      if (Lookup()) return;
      word.SetLength(j); /*
                          * try removing -e/ance altogether
                          * (disappearance/disappear)
                          */
      k = j - 1;
      if (Lookup()) return;
      word.UnsafeWrite(word_char); /* restore the original ending */
      word.Append("nce");
      k = old_k;
      // nolookup() because we restored the original ending
    }
  }

  /* handle -ency and -ancy */
  /// <summary>Handles words ending in "-ency" or "-ancy", mapping them to "-nt" or "-nce".</summary>
  private void NcyEndings() {
    if (EndsIn('n', 'c', 'y')) {
      if (!((word.CharAt(j) == 'e') || (word.CharAt(j) == 'a'))) return;
      word.SetCharAt(j + 2, 't'); /* try converting -ncy to -nt */
      word.SetLength(j + 3);
      k = j + 2;

      if (Lookup()) return;

      word.SetCharAt(j + 2, 'c'); /* the default is to convert it to -nce */
      word.UnsafeWrite('e');
      k = j + 3;
      Lookup();
    }
  }

  /* handle -ness */
  /// <summary>Strips the "-ness" ending, turning a final "i" of the stem back into "y".</summary>
  private void NessEndings() {
    if (EndsIn('n', 'e', 's', 's')) {
      /*
       * this is a very productive endings, so
       * just accept it
       */
      word.SetLength(j + 1);
      k = j;
      if (word.CharAt(j) == 'i') word.SetCharAt(j, 'y');
      Lookup();
    }
  }

  /* convert past tense (-ed) to present, and `-ied' to `y' */
  /// <summary>Handles the past tense endings "-ed" and "-ied".</summary>
  private void PastTense() {
    /*
     * Handle words less than 5 letters with a direct mapping This prevents
     * (fled -> fl).
     */
    if (word.Length <= 4) return;

    if (EndsIn('i', 'e', 'd')) {
      ResolveIedEnding();
      return;
    }

    /* the VowelInStem() is necessary so we don't stem acronyms */
    if (EndsIn('e', 'd') && VowelInStem()) {
      /* see if the root ends in `e' */
      word.SetLength(j + 2);
      k = j + 1;

      if (IsDictionaryRoot()) return;

      /* try removing the "ed" */
      word.SetLength(j + 1);
      k = j;
      if (Lookup()) return;

      /*
       * try removing a doubled consonant. if the root isn't found in the
       * dictionary, the default is to leave it doubled. This will correctly
       * capture `backfilled' -> `backfill' instead of `backfill' ->
       * `backfille', and seems correct most of the time
       */

      if (DoubleC(k)) {
        ResolveDoubledConsonant();
        return;
      }

      /* if we have a `un-' prefix, then leave the word alone */
      /* (this will sometimes screw up with `under-', but we */
      /* will take care of that later) */

      if ((word.CharAt(0) == 'u') && (word.CharAt(1) == 'n')) {
        word.UnsafeWrite('e');
        word.UnsafeWrite('d');
        k = k + 2;
        // nolookup()
        return;
      }

      /*
       * it wasn't found by just removing the `d' or the `ed', so prefer to end
       * with an `e' (e.g., `microcoded' -> `microcode').
       */

      word.SetLength(j + 1);
      word.UnsafeWrite('e');
      k = j + 1;
      // nolookup() - we already tried the "e" ending
    }
  }

  /// <summary>Reads the character before the last one.</summary>
  /// <returns>The second to last character of the word.</returns>
  private char PenultChar() {
    return word.CharAt(k - 1);
  }

  /* Convert plurals to singular form, and '-ies' to 'y' */
  /// <summary>Turns plural endings ("-ies", "-es" and a final "s") into the singular.</summary>
  private void Plural() {
    if (word.CharAt(k) == 's') {
      if (EndsIn('i', 'e', 's')) {
        word.SetLength(j + 3);
        k--;
        if (Lookup()) /* ensure calories -> calorie */ return;
        k++;
        word.UnsafeWrite('s');
        SetSuffix("y");
        Lookup();
      } else if (EndsIn('e', 's')) {
        ResolveEsPlural();
      } else {
        if (word.Length > 3 && PenultChar() != 's' && !EndsIn('o', 'u', 's')) {
          /* unless the word ends in "ous" or a double "s", remove the final "s" */

          word.SetLength(k);
          k--;
          Lookup();
        }
      }
    }
  }

  /// <summary>Picks the best root for an "-al" word when plain removal did not find one, covering "-ical" and "-ial".</summary>
  /// <param name="old_k">The index of the last character of the word before the ending was removed.</param>
  private void RefineAlEnding(int old_k) {
    if (StemEndsWith('i', 'c')) {
      word.SetLength(j - 1); /* try removing -ical */
      k = j - 2;
      if (Lookup()) return;

      word.SetLength(j - 1);
      word.UnsafeWrite('y'); /* try turning -ical to -y (e.g., bibliographical) */
      k = j - 1;
      if (Lookup()) return;

      word.SetLength(j - 1);
      word.Append("ic"); /* the default is to convert -ical to -ic */
      k = j;
      // nolookup() ... converting ical to ic means removing "al" which we
      // already tried
      Lookup();
      return;
    }

    if (word.CharAt(j) == 'i') {
      /* sometimes -ial endings should be removed */
      word.SetLength(j); /* (sometimes it gets turned into -y, but we */
      k = j - 1; /* aren't dealing with that case for now) */
      if (Lookup()) return;
      word.Append("ial");
      k = old_k;
      Lookup();
    }
  }

  /// <summary>Drops a doubled final consonant of the stem if that gives a dictionary word, and restores it otherwise.</summary>
  private void ResolveDoubledConsonant() {
    word.SetLength(k);
    k--;
    if (Lookup()) return;
    word.UnsafeWrite(word.CharAt(k));
    k++;
    Lookup();
  }

  /// <summary>Decides for an "-es" plural whether to remove just the "s" or the whole "es".</summary>
  private void ResolveEsPlural() {
    /* try just removing the "s" */
    word.SetLength(j + 2);
    k--;

    /*
     * note: don't check for exceptions here. So, `aides' -> `aide', but
     * `aided' -> `aid'. The exception for double s is used to prevent
     * crosses -> crosse. This is actually correct if crosses is a plural
     * noun (a type of racket used in lacrosse), but the verb is much more
     * common
     */

    bool tryE = j > 0 && !((word.CharAt(j) == 's') && (word.CharAt(j - 1) == 's'));
    if (tryE && Lookup()) return;

    /* try removing the "es" */

    word.SetLength(j + 1);
    k--;
    if (Lookup()) return;

    /* the default is to retain the "e" */
    word.UnsafeWrite('e');
    k++;

    if (!tryE) Lookup(); // if we didn't try the "e" ending before
  }

  /// <summary>Turns an "-ied" ending into "-ie" when that is a dictionary word and into "-y" otherwise.</summary>
  private void ResolveIedEnding() {
    word.SetLength(j + 3);
    k--;
    if (Lookup()) /* we almost always want to convert -ied to -y, but */
      return; /* this isn't true for short words (died->die) */
    k++; /* I don't know any long words that this applies to, */
    word.UnsafeWrite('d'); /* but just in case... */
    SetSuffix("y");
    Lookup();
  }

  /// <summary>Tries root spellings for an "-er" or "-or" word and restores the ending when none is a dictionary word.</summary>
  /// <param name="old_k">The index of the last character of the original word.</param>
  /// <param name="word_char">The vowel of the ending, either "e" or "o".</param>
  private void RestoreAgentEnding(int old_k, char word_char) {
    word.SetLength(j + 2); /* remove the -r ending */
    k = j + 1;
    if (Lookup()) return;
    word.SetLength(j + 1); /* try removing -er/-or */
    k = j;
    if (Lookup()) return;
    word.UnsafeWrite('e'); /* try removing -or and adding -e */
    k = j + 1;
    if (Lookup()) return;
    word.SetLength(j + 1);
    word.UnsafeWrite(word_char);
    word.UnsafeWrite('r'); /* restore the word to the way it was */
    k = old_k;
    // nolookup()
  }

  /// <summary>After "-ing" is removed, keeps the bare stem when it ends in two consonants and adds "e" otherwise.</summary>
  private void RestoreAspectEnding() {
    /*
     * the word wasn't in the dictionary after removing the stem, and then
     * checking with and without a final `e'. The default is to add an `e'
     * unless the word ends in two consonants, so `microcoding' ->
     * `microcode'. The two consonants restriction wouldn't normally be
     * necessary, but is needed because we don't try to deal with prefixes and
     * compounds, and most of the time it is correct (e.g., footstamping ->
     * footstamp, not footstampe; however, decoupled -> decoupl). We can
     * prevent almost all of the incorrect stems if we try to do some prefix
     * analysis first
     */

    if ((j > 0) && IsCons(j) && IsCons(j - 1)) {
      k = j;
      word.SetLength(k + 1);
      // nolookup() because we already did according to the comment
      return;
    }

    word.SetLength(j + 1);
    word.UnsafeWrite('e');
    k = j + 1;
    // nolookup(); we already tried an 'e' ending
  }

  /* replace old suffix with s */
  /// <summary>Replaces the suffix after the stem with the first characters of a string.</summary>
  /// <param name="s">The replacement suffix.</param>
  /// <param name="len">The number of characters of <paramref name="s"/> to use.</param>
  private void SetSuff(string s, int len) {
    word.SetLength(j + 1);
    for (int l = 0; l < len; l++) {
      word.UnsafeWrite(s[l]);
    }
    k = j + len;
  }

  /// <summary>Replaces the suffix after the stem with a string.</summary>
  /// <param name="s">The replacement suffix.</param>
  private void SetSuffix(string s) {
    SetSuff(s, s.Length);
  }

  /// <summary>Tests the last two characters of the stem, ignoring the matched suffix.</summary>
  /// <param name="first">The second to last character of the stem.</param>
  /// <param name="second">The last character of the stem.</param>
  /// <returns><c>true</c> if the stem ends with the two characters.</returns>
  private bool StemEndsWith(char first, char second) {
    return j > 0 && word.CharAt(j - 1) == first && word.CharAt(j) == second;
  }

  /* length of stem within word */
  /// <summary>The number of characters in the stem before the matched suffix.</summary>
  /// <returns>The stem length.</returns>
  private int StemLength() {
    return j + 1;
  }

  /// <summary>Tries the "-ier" to "-y" and "-eer" removal forms of an agent word.</summary>
  /// <returns><c>true</c> if one of the forms applied.</returns>
  private bool TryAgentVariant() {
    if (word.CharAt(j) == 'i') {
      /* do we have a -ier ending? */
      word.SetCharAt(j, 'y');
      word.SetLength(j + 1);
      k = j;
      if (Lookup()) /* yes, so check against the dictionary */ return true;
      word.SetCharAt(j, 'i'); /* restore the endings */
      word.UnsafeWrite('e');
    }

    if (word.CharAt(j) == 'e') {
      /* handle -eer */
      word.SetLength(j);
      k = j - 1;
      if (Lookup()) return true;
      word.UnsafeWrite('e');
    }
    return false;
  }

  /// <summary>Tries the "-ate", "-e" and bare forms of an "-ation" word, restoring the ending when none is a dictionary word.</summary>
  /// <param name="old_k">The index of the last character of the original word.</param>
  /// <returns><c>true</c> if a dictionary root was found.</returns>
  private bool TryAtionEnding(int old_k) {
    word.SetLength(j + 3);
    word.UnsafeWrite('e');
    k = j + 3;
    if (Lookup()) {
      /* remove -ion and add `e', and check against the dictionary */
      return true; /* (elimination -> eliminate) */
    }

    word.SetLength(j + 1);
    word.UnsafeWrite('e');
    // remove -ation and add `e', and check against the dictionary
    k = j + 1;
    if (Lookup()) return true;

    word.SetLength(j + 1);
    // just remove -ation (resignation->resign) and check dictionary
    k = j;
    if (Lookup()) return true;

    /* restore original values */
    word.SetLength(j + 1);
    word.Append("ation");
    k = old_k;
    return false;
  }

  /// <summary>Handles the longer "-ition", "-ation" and "-ication" forms of an "-ion" word.</summary>
  /// <param name="old_k">The index of the last character of the original word.</param>
  /// <returns><c>true</c> if one of those forms applied.</returns>
  private bool TryIonExtension(int old_k) {
    if (EndsIn(ition)) {
      if (TryIonVariant("ition", 'e', old_k)) return true;
    } else if (EndsIn(ation) && TryAtionEnding(old_k)) {
      return true;
    }

    /*
     * test -ication after -ation is attempted (e.g., `complication->complicate'
     * rather than `complication->comply')
     */

    return EndsIn(ication) && TryIonVariant("ication", 'y', old_k);
  }

  /// <summary>Replaces a suffix with one character and keeps the change only if it gives a dictionary word.</summary>
  /// <param name="suffix">The suffix to test for.</param>
  /// <param name="replacement">The character written in place of the suffix.</param>
  /// <param name="old_k">The index of the last character of the original word, used to restore it.</param>
  /// <returns><c>true</c> if the shortened word is in the dictionary.</returns>
  private bool TryIonVariant(string suffix, char replacement, int old_k) {
    word.SetLength(j + 1);
    word.UnsafeWrite(replacement);
    k = j + 1;
    if (Lookup()) return true;

    word.SetLength(j + 1);
    word.Append(suffix);
    k = old_k;
    return false;
  }

  /// <summary>Tests whether the stem before the matched suffix contains a vowel.</summary>
  /// <returns><c>true</c> if the stem has at least one vowel.</returns>
  private bool VowelInStem() {
    for (int i = 0; i < StemLength(); i++) {
      if (IsVowel(i)) return true;
    }
    return false;
  }

  /// <summary>Finds the dictionary entry for the current word, caching it unless it is an exception.</summary>
  /// <returns>The entry, or <c>null</c> when the word is not listed.</returns>
  private DictEntry? WordInDict() {
    if (matchedEntry != null) return matchedEntry;
    DictEntry? e = DictGet(word.AsSpan());
    if (e != null && !e.exception) {
      matchedEntry = e; // only cache if it's not an exception.
    }
    return e;
  }

  /// <summary>A dictionary word, with the root it should be replaced by and whether it is an exception to the rules.</summary>
  private sealed class DictEntry {
    public readonly bool exception;
    public readonly string? Root;

    /// <summary>Creates a dictionary entry.</summary>
    /// <param name="root">The stem to return for the word, or <c>null</c> to keep the word itself.</param>
    /// <param name="isException">Whether the word is an exception that the suffix rules must not treat as a root.</param>
    public DictEntry(string? root, bool isException) {
      this.Root = root;
      this.exception = isException;
    }
  }
}
}
