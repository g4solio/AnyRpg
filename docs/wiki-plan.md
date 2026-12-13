# Wiki plan

The GitHub wiki of the repository is empty. This plan says what goes in it, and the folder [wiki](../wiki)
holds the first pages, laid out so that publishing them is a plain copy. Nothing is published yet.

## Who it is for

| Reader | Comes for | Starts at |
|---|---|---|
| A rule author, who writes the rules of a game in YAML | How to write a rulebook, the exact meaning of a keyword, what a mistake means | Your first rule file |
| A developer, who uses the engine from C# | How to build it, call it, read the sheet, and what it throws | Getting started |
| A player or a game master | What the engine does for a table, and what it does not | Home |

## Who says what: the wiki and docs

The single source for the keyword reference is [docs/rule-files.md](rule-files.md), in the repository. Why:

- A keyword changes with the code that reads it. In the repository the reference changes in the same pull request,
  is reviewed with it, and matches every commit. The commits so far did exactly that.
- The code points at it: `Keywords.cs`, `RuleFile.cs` and `Choice.cs` name `docs/rule-files.md`.
- A GitHub wiki is a repository of its own, edited outside pull requests. Nothing checks it against the code.

So the work is shared this way:

- `docs/` holds what must change with the code: the rule file reference (the ideas, every keyword, the patterns, every mistake),
  and this plan. Each rulebook has a README in its folder that says what it holds.
- The root README is the front page: the goal, a taste of the rules, the folders, how to build, one short C# example.
- The wiki holds what teaches: tutorials, explanations walked through an example, the guide to the C# API,
  answers for players and game masters.
- A wiki page does not say again what a keyword means. It uses the keyword in its example and links to the section of the reference.
- The wiki links into the repository with absolute links to `blob/main`. `docs/` does not link to the wiki until it is published.

Two overlaps are kept on purpose:

- The README's "Use it from C#" and the page Getting started: the first is a short taste, the second a walk-through.
- The reference's "The idea" and the page How a sheet is worked out: the reference states how the stack and the passes work,
  in a few lines; the page follows them on an example, pass by pass.

## Page tree

```
  Home                                   drafted
  |-- Getting started                    drafted
  |-- Your first rule file               drafted
  |-- How a sheet is worked out          drafted
  |-- Using the engine from code         drafted
  |-- For players and game masters       planned
  |-- Glossary                           planned
  |-- Writing a class                    planned
  |-- A tour of the D&D 5e rules         planned
  |-- Contributing                       planned

  _Sidebar, _Footer                      drafted
  Rule file reference                    in the repository: docs/rule-files.md
```

| Page | File | For | What it holds |
|---|---|---|---|
| Home | `Home.md` | everyone | What MyRpg is, what it does and does not do yet, where each reader starts. |
| Getting started | `Getting-started.md` | developers, rule authors | Clone, run the tests, make a console program that references the engine, work out a D&D sheet. |
| Your first rule file | `Your-first-rule-file.md` | rule authors | A tutorial: a tiny invented game, the courier game, written from nothing: values, a layer, a choice, a check, an item, two mistakes. It reuses the program of Getting started. |
| How a sheet is worked out | `How-a-sheet-is-worked-out.md` | everyone | The stack, the passes, the order of the operations, the steps, the checks, on the courier game. |
| Using the engine from code | `Using-the-engine-from-code.md` | developers | The two projects, `Rulebook`, `Character`, choices, `Sheet`, the exceptions, layers and rules written in C#. |
| For players and game masters | `For-players-and-game-masters.md` | players, game masters | Questions and answers: does it stop me from breaking a rule, can my table play a house rule, where does a number come from, does it roll dice, can I save a character, which games it knows. |
| Glossary | `Glossary.md` | everyone | One line for each word (layer, base layer, sheet, value, step, pass, `Player`, choice, pick, group, part, check, rulebook), each with a link to its section of the reference. |
| Writing a class | `Writing-a-class.md` | rule authors | A second tutorial on the courier game: a calling written level by level with `levels` and `counts`, a choice at a level, and a layer whose parts wait for a level with `with`. |
| A tour of the D&D 5e rules | `A-tour-of-the-DnD-5e-rules.md` | rule authors | How the D&D files use the engine: the base layer, the first class, armor as a formula replaced, flags and counts, subclasses as parts. It links to the files; the rulebook README stays the list of what is there. |
| Contributing | `Contributing.md` | contributors | How to add a rulebook, how the tests read the rules as they ship, how rule files are written (comments, summaries not original text, the license of SRD material), how to change the wiki. |

The planned pages, in the order to write them: For players and game masters (the third reader has only Home today),
Glossary, Writing a class, A tour of the D&D 5e rules, Contributing.

## Conventions

- File names are words joined by hyphens, in sentence case: `Your-first-rule-file.md` shows as "Your first rule file".
  No `#` or other punctuation in a name: hence "Using the engine from code", not "from C#".
- A link between pages is written `[[Text|Page-name]]`, which a GitHub wiki resolves to the page.
  Not inside a Markdown table: the `|` of the link would split the cell.
- A link into the repository is absolute: `https://github.com/g4solio/MyRpg/blob/main/...`.
- Examples that show the engine use the courier game, not an existing game. Examples about the D&D rulebook use D&D.
- Every YAML and C# example runs on the engine as it is, and every output is pasted from a real run.
- The voice of `docs/`: plain, short sentences. ASCII only, and pictures in ASCII.
- Line endings are CRLF, like the rest of the working tree.

## How the examples were checked

At commit `c82278a`, in a copy outside the repository:

- Every YAML block of the README, `docs/rule-files.md` and `wiki/` was read with `Rulebook.Parse`,
  with the D&D or courier layers it names, and a sheet was worked out with all its layers.
- The programs of Getting started and of every step of Your first rule file were built and run.
  Their code and output blocks were compared with what ran, character for character.
- The C# examples of the README and of Using the engine from code were compiled and run.
- The numbers of the pictures were worked out by the engine, the passes of How a sheet is worked out included.

At commit `9ad8494`, when the courier game became the rulebook `rules/couriers`, its two pages were played again the same way:
every step of Your first rule file, and the stack, the passes and the steps of How a sheet is worked out.
Every block was still what the engine does.

A test in `tests/` that reads the YAML blocks of `docs/` and `wiki/` would catch an example that a change of the engine breaks.
It is not written: see the open questions.

## Keeping the wiki true

The courier game is a rulebook of the repository, [rules/couriers](../rules/couriers): the three files of Your first rule file,
as the page leaves them at its last step. `tests/MyRpg.Tests/CourierTests.cs` plays the tutorial on it, step by step,
and asserts the numbers that Your first rule file and How a sheet is worked out print.
So a change of the engine that moves one of those numbers fails a test, and the rulebook, the test and the two pages change together.
The pictures of the passes are not tested: the engine shows only the finished sheet.

When the engine changes what a choice does, these spots change with the reference:
the section "Answer choices" of Using the engine from code (what `OpenChoices` holds, what `Choose` refuses),
and step 4 of Your first rule file (`pick`).
When `levels` or `counts` change what they do, Writing a class changes with the reference.

## Publishing

A GitHub wiki is a git repository of its own, next to the code: `https://github.com/g4solio/MyRpg.wiki.git`.
These steps are not run yet:

1. On GitHub, in Settings > General > Features, tick Wikis.
   Tick "Restrict editing to collaborators only" too, if `wiki/` stays the source (see the open questions).
2. Open the Wiki tab and save a first page, with any text. The wiki repository exists only once a page is saved.
3. Clone the wiki repository next to the code:
   ```
   git clone https://github.com/g4solio/MyRpg.wiki.git
   ```
4. Copy the pages over. `Home.md` replaces the first page:
   ```
   cp MyRpg/wiki/*.md MyRpg.wiki/
   ```
5. Commit and push, on the branch the wiki repository already has: GitHub shows that one only.
   ```
   cd MyRpg.wiki
   git add .
   git commit -m "Publish the first wiki pages"
   git push
   ```
6. Check on github.com: the sidebar, the footer, the links between pages, the links into the repository.
7. Point the README at the wiki, in place of its line about `wiki/` and this plan.

Later, a GitHub Action could do steps 3 to 5 on every push to main that changes `wiki/`.
It needs a token allowed to push to the wiki repository.

## Open questions for the owner

1. Where do the pages live once published? Proposed: `wiki/` in this repository stays the source, changed with pull requests
   and copied to the wiki, and the wiki is closed to edits from the web. The other way: the wiki repository becomes the source,
   and `wiki/` goes away. The footer of the draft assumes the first.
2. Publish by hand, or with a GitHub Action?
3. Is the courier game right for the tutorials, and should Writing a class go on with it?
4. Answered: `Level` and `MonkLevel` are no words of the engine. A layer names with `counts` the values its levels add 1 to,
   so Writing a class no longer waits for this.
5. Should the guide to the C# API move into `docs/`, like the reference, once the API changes more often?
6. Should a test check the examples of `docs/` and `wiki/`?
7. Is a NuGet package planned? Getting started would reference it in place of the project.
