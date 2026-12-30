---
title: Chinese Profanity Filter for C#: Detect and Mask Swear Words
description: Detect and mask Chinese swear words and sexual vulgarity in C#, covering Mandarin and Taiwanese Hokkien terms as well as homophones, full-width characters and symbols inserted between characters. It judges a word by how it is used in the sentence, so everyday words such as 操場 and 幹部 aren't masked; being rule-based, it still misses some and flags some wrongly.
path: /en/profanity
order: 60
nav: Profanity filter
---
# Chinese Profanity Filter

`ChineseProfanity.Contains` tells you whether text contains profanity, and `ChineseProfanity.Replace` replaces it with the same number of ○ characters, leaving the rest of the text untouched.

## How do I detect and mask Chinese profanity in C#? {#quick-start}

Install TaiwanUtilities from NuGet, then call `ChineseProfanity.Contains` to detect profanity and `ChineseProfanity.Replace` to mask it. Masking keeps the string the same length and uses ○ by default, or any other character you choose. The word lists and rules are compiled into the package, so nothing goes online, and `null` or whitespace input never counts as profanity.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Detect and mask
using TaiwanUtilities;

bool hit = ChineseProfanity.Contains("靠北，又塞車了");          // true
string? masked = ChineseProfanity.Replace("靠北，又塞車了");     // "○○，又塞車了"
string? stars = ChineseProfanity.Replace("靠北，又塞車了", '*'); // "**，又塞車了"

bool road = ChineseProfanity.Contains("車子靠北邊走");           // false (here 靠北邊 is a direction: "keep to the north side")
bool field = ChineseProfanity.Contains("今天在操場跑步三圈");    // false
```

## Which type and method should I use? {#api-overview}

The entry point is the static class `ChineseProfanity`, with just two method groups, `Contains` and `Replace`; each can take a `ChineseProfanityMode` that says how ambiguous words are handled, and the default is `Strict`. `Contains` only checks and never changes the text; to mask, call `Replace`. The mask character can be a `ProfanityReplacementCharacters` constant or any `char`.

| Task | Call | Returns |
|---|---|---|
| Check for profanity | [`ChineseProfanity.Contains(string?)`](/api/chinese-profanity#contains-string) (Chinese) | `bool` |
| Check with a given mode | [`ChineseProfanity.Contains(string?, ChineseProfanityMode)`](/api/chinese-profanity#contains-string-chinese-profanity-mode) (Chinese) | `bool` |
| Mask with ○ | [`ChineseProfanity.Replace(string?)`](/api/chinese-profanity#replace-string) (Chinese) | `string?` |
| Mask with a given character | [`ChineseProfanity.Replace(string?, char)`](/api/chinese-profanity#replace-string-char) (Chinese) | `string?` |
| Mask with a given mode | [`ChineseProfanity.Replace(string?, ChineseProfanityMode)`](/api/chinese-profanity#replace-string-chinese-profanity-mode) (Chinese), [`ChineseProfanity.Replace(string?, char, ChineseProfanityMode)`](/api/chinese-profanity#replace-string-char-chinese-profanity-mode) (Chinese) | `string?` |
| Ready-made mask characters | [`ProfanityReplacementCharacters.WhiteCircle`](/api/profanity-replacement-characters#white-circle) (Chinese) (○), [`ProfanityReplacementCharacters.HalfWidthAsterisk`](/api/profanity-replacement-characters#half-width-asterisk) (Chinese) (*), [`ProfanityReplacementCharacters.FullWidthAsterisk`](/api/profanity-replacement-characters#full-width-asterisk) (Chinese) (＊) | `char` |

`Replace` returns `null` when given `null`, and the original string when there is no profanity. An undefined `ChineseProfanityMode` value throws `ArgumentOutOfRangeException`.

## Which words and spellings are detected? {#coverage}

The filter works at an adults-only (18+) level: insults and sexual vulgarity both count, in both Mandarin and Taiwanese Hokkien, and common English swear words are included too. Before matching, it converts full-width characters to half-width, normalises letter case, maps common Simplified characters to Traditional and skips symbols and spaces inserted between characters, so homophones and deliberately broken-up spellings are caught as well.

```csharp Evasive spellings
bool homophone = ChineseProfanity.Contains("靠杯喔");    // true (homophone)
bool dotted = ChineseProfanity.Contains("靠.北");        // true (symbol inserted in the middle)
string? masked = ChineseProfanity.Replace("靠 北啦");    // "○○○啦" (the space in between is masked too)
bool cadre = ChineseProfanity.Contains("幹部開會");      // false (everyday word)
```

Whether a character is profane depends on how it is used in the sentence: 幹部 (cadre) and 操場 (sports field) are everyday words, and the library excludes words like these with a safe-word list. Accusatory or judgemental words only match in direct insults; 瘋子 (lunatic), for example, has to appear as 你這個瘋子 ("you lunatic") to count. Most spellings in Zhuyin (bopomofo) aren't caught: 靠ㄅㄟ, for instance, doesn't match.

## How do I choose between Strict and Lenient? {#modes}

Some words can be profanity or ordinary usage — 幹, for example, can also mean "to do". When the meaning can't be determined, `Strict` (the default) errs on the side of masking, missing little but masking some normal sentences, while `Lenient` only masks when there is evidence, rarely masking by mistake but missing insults without clear markers. Clear profanity and clearly ordinary usage give the same result in both modes.

```csharp The two modes
bool strict = ChineseProfanity.Contains("這件事誰來幹");                                // true
bool lenient = ChineseProfanity.Contains("這件事誰來幹", ChineseProfanityMode.Lenient); // false

// Clear profanity matches in both modes
bool both = ChineseProfanity.Contains("幹，好煩", ChineseProfanityMode.Lenient);        // true
```

| Mode | When it can't tell | Suited to |
|---|---|---|
| `Strict` (default) | Masks it as profanity | Places where nothing may slip through, such as publicly displayed comments and nicknames |
| `Lenient` | Lets it through, masking only with evidence | Places where a wrong mask costs more than a miss, such as pet or livestock content that mentions animals with words like 母狗 (female dog) and 母豬 (sow) |

Whatever `Lenient` matches, `Strict` matches too. For 幹 on its own, measured on acceptance sentences written separately by a language model (about 200 that should be masked and about 200 that shouldn't), `Strict` caught 100% of the sentences that should be masked but wrongly flagged 41% of those that shouldn't; `Lenient` caught 88% with 0% wrongly flagged.

## How accurate is it? {#accuracy}

The filter relies entirely on rules, so it misses some profanity and flags some text wrongly. Measured on 29 November 2026 in `Strict` mode on public forum corpora, it caught 99.2% of sentences containing vulgar words, while 2.98% of comments labelled "not insulting" were flagged; some of those do contain vulgar words, just not aimed at anyone. Rule changes made since then have shifted the numbers slightly.

- The corpora are two collections of PTT and Twitch comments compiled by the Natural Language Processing Lab at National Taiwan Ocean University: TOCP annotates vulgar words word by word, and TOCAB labels whether each comment is insulting.
- Only 53.0% of the comments labelled "insulting" matched: personal attacks without swear words are outside the scope of detection.
- Forum comments contain far more insults than ordinary text, so the rates of false positives and misses may differ for customer service messages or product reviews.
- The methodology, the decisions on individual words and the known limitations are in [docs/PROFANITY_FALSE_POSITIVE_REVIEW.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/PROFANITY_FALSE_POSITIVE_REVIEW.md) on GitHub.

## Common pitfalls {#pitfalls}

Most problems come from treating the result as definitive: `Strict` masks some normal sentences, and personal attacks without swear words aren't caught. Masked text is only for display and shouldn't replace the original, and a mode value read from a configuration file has to be checked first.

- **Blocking whole comments with `Contains`**: in `Strict` mode, 這件事誰來幹 ("who's going to do this?") also matches, so blocking whole comments hurts legitimate ones. Use `Replace` to mask only the matched words, or switch to `Lenient`; if you need to reject whole posts, add human review.
- **Saving masked text back to the database**: the original is lost, and you can't check it again after a newer package version adjusts the word lists. Store the original and call `Replace` when displaying it.
- **Using it to detect personal attacks**: it only looks at swear words and vulgarity, so attacks without them, such as 你很沒用 ("you're useless"), don't match. Combine it with user reports or human moderation when you need to judge abusive speech.
- **Casting a mode read from a configuration file directly**: `(ChineseProfanityMode)2` isn't a defined value, so `Contains` and `Replace` throw `ArgumentOutOfRangeException`. Always check with `Enum.IsDefined` after reading it; `Enum.TryParse` also returns `true` for numeric strings such as `"2"`, so check after parsing too.

## How does it compare with other approaches? {#comparison}

Other common ways to filter Chinese profanity are maintaining your own keyword list, using a cloud content moderation service, and human moderation. They differ in how many false positives they produce, whether users' text is sent to a third party, and whether they understand Taiwanese Mandarin, Hokkien terms and evasive spellings.

```csharp False positives from keyword matching
bool naive = "今天在操場跑步三圈".Contains('操');                // true
bool library = ChineseProfanity.Contains("今天在操場跑步三圈");  // false
```

- **Your own keyword list**: the simplest option, but substring matching flags 操場 and 幹部 as profanity too. Homophones, full-width characters and inserted symbols all need separate handling, and the longer the list, the more false positives.
- **Cloud content moderation services**: they understand context and support many languages. They need the network, cost money and send users' text to a third party; how well they handle Taiwanese usage and Hokkien depends on the service, so test with your own data before adopting one.
- **Human moderation**: the most accurate, but expensive and too slow for real-time display. Best for reported content or anything the filter isn't sure about.
- **TaiwanUtilities `ChineseProfanity`**: offline and free, understands Mandarin and Hokkien terms and common evasive spellings, and every result can be explained by its rules. It can't catch personal attacks without swear words, and `Strict` mode masks a few normal sentences.

## Related features {#related}

TaiwanUtilities' other features also handle Taiwan-specific text and data: converting Chinese numerals and uppercase amounts, and parsing and formatting ROC dates. Whether anything goes online at run time, commercial use, and what to change when upgrading from 2.x are covered in the FAQ.

:::cards
- [Chinese numerals and uppercase amounts](/en/chinese-numerals) Convert between Chinese numerals, uppercase money amounts and decimal; the cheque style ends at whole yuan (元整). `ChineseNumeric` `ChineseCurrency`
- [ROC dates](/en/roc-date) Parse and format ROC dates and convert them to and from DateTime, including dates before 1912. `RocDateTime`
- [FAQ](/en/faq#offline) Whether it reads files or goes online at run time, commercial use, and where the data comes from.
:::
