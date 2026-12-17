# Strings

Every text the mod speaks is in `assets/locale/en/<area>.json`. Text that comes from the game is already translated and is never added there.

The tools need Python 3.9 or later and nothing else. Run them from the repo folder.

## Add a string

1. Add it to your area's English table: `"map.cursor.plot": "{name}, plot"`. Keys are unique across all tables, so start each with its area name.
2. Variables have names in braces. Format numbers in code before passing them.
3. Speak it with `Loc.T("map.cursor.plot", new { name })`, which finds the key in whichever table holds it.
4. A key that starts with an underscore is a comment for translators.

A string that is not translated yet is spoken in English.

After changing, renaming or removing an English string, run `python3 tools/strings/loc.py record` and commit what it writes. See Changed English.

## The game's words

The player hears only words the game shows players, never the names the code uses. Write wording of the mod's own only when the game has none for the thing, and keep it terse.

Where the game has a text for exactly the same thing, do not write a string: name the game's text. The value is `@`, the game's string table and entry joined by a slash, a space, and the English words: `"@Table/Entry English words"`.

- The mod reads that text from the game through Unity Localization, so every language is right by itself.
- A translation may hold the key all the same, to replace a game text that reads badly aloud.
- The English words are spoken only while the game's texts are not loaded.
- It must be the same thing, not only the same English word.

## Plural forms

A string that changes with a number is a plural entry: an object with one text per plural category.

`"map.plots.free": { "one": "{count} free plot", "other": "{count} free plots" }`

The categories each language needs, exactly these and no others:

- English, German, Spanish, Mexican Spanish, French, both Portuguese and Italian: `one`, `other`.
- Polish, Russian and Ukrainian: `one`, `few`, `many`.
- Czech: `one`, `few` (2 to 4), `other`.
- Both Chinese, Japanese and Korean: `other`.
- Hungarian and Turkish: `other`. A counted noun stays singular there.

## Check

`python3 tools/strings/loc.py check`

It fails when a key the code uses is not in the English table, an English key is not used, a call does not pass a variable its string needs, a translation's variables differ from the English, a plural entry is wrong, or a table is not valid JSON.

It reads the source without compiling it:

- Write keys as literals. `on ? "a" : "b"` and constants are fine.
- A parameter or property that takes a key should have a name like `labelKey` or `textKey`.
- A key built at run time is declared in a comment, with a star for the changing part: `// loc-used: map.terrain.*`

## Languages

The folders are named by the game's locale codes in lower case: cs-cz, de, es, es-mx, fr, hu-hu, it, ja-jp, ko-kr, pl, pt-br, pt-pt, ru, tr-tr, uk, zh-cn and zh-tw. A new one also needs its plural rule in `src/Localization/PluralRules.cs` and `tools/strings/tables.py`.

The strings for the menus, settings and speech came with their translations from Stormwatcher. pt-pt holds Stormwatcher's Brazilian Portuguese until someone translates it.

- `python3 tools/strings/loc.py todo --lang de` lists what is untranslated, then translations made from an older English. `--out todo.json` writes it to a file. `--same` lists translations identical to the English.

## Changed English

`tools/strings/sources` remembers which English each translation was made from. When the English changes, `todo` lists the translation with the old and the new text, and the mod keeps speaking it meanwhile.

`python3 tools/strings/loc.py record` brings that up to date. Run it after translating, and after changing English. A translation still right after its English changed is kept with `--keep the.key`.
