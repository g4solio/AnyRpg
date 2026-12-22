# Writing the docs

This page is for whoever changes the README, `docs/` or the wiki: the owner, a contributor, an agent.

## Where each text lives

| Text | What it holds | Why there |
|---|---|---|
| [README.md](../README.md) | The front page: what AnyRpg does, one sheet, one rule changed, which page is whose. | GitHub shows it first. |
| [docs/rule-files.md](rule-files.md) | The reference: every keyword, every mistake, the character file. | Code and tests cite it, and it changes in the same pull request as the code. |
| [docs/using-the-engine-from-code.md](using-the-engine-from-code.md) | The C# guide: load a rulebook, keep a character, read its sheet. | It names the members of the code, and it changes in the same pull request as the code. |
| [docs/the-studio.md](the-studio.md) | The studio: how to start it, and what its window shows. | It changes in the same pull request as the window. |
| `rules/<game>/README.md` | What a rulebook holds, and how its values are named. | It sits next to the rule files. |
| [wiki/](../wiki) | Pages that teach, each on an example. | They are read in order; the reference is looked up. |

The wiki leaves the details to the reference. [Writing a class](https://github.com/g4solio/AnyRpg/wiki/Writing-a-class) writes:

```
[`levels`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#levels) makes a layer of each level,
named after it: `Rider 1`, `Rider 2`, `Rider 3`.
```

A wiki page says what a keyword does in its own example, and links the reference for everything else.

A test cites a heading of the reference by name: `What docs/rule-files.md says in "Parts that wait for another layer".`
Code comments do too, and pages link to these headings. So rename a heading only together with everything that cites it.
`git grep -n --untracked "rule-files.md"` finds all of it but the reference's own links, like `(#operations)`.

## Conventions

- A wiki page's file name is words joined by hyphens, in sentence case, with no punctuation:
  `How-a-sheet-is-worked-out.md` shows as "How a sheet is worked out".
- A wiki page starts with its first sentence, not with a `#` title: GitHub shows the page name above it. `Home.md` is the exception.
- A link between wiki pages is `[[Your first rule file|Your-first-rule-file]]`: the words shown, then the file name without `.md`.
  Never put one in a table: its `|` splits the cell.
- A link to a section of another wiki page is absolute: `https://github.com/g4solio/AnyRpg/wiki/Getting-started#where-to-keep-your-characters`.
- A link from the wiki into the repository is absolute: `https://github.com/g4solio/AnyRpg/blob/main/rules/couriers/base.yml`
  for a file, `https://github.com/g4solio/AnyRpg/tree/main/rules/couriers` for a folder.
- A link to a wiki page from any file of the repository, a rulebook README too, is absolute:
  `https://github.com/g4solio/AnyRpg/wiki/Getting-started`. A relative one opens the source of the page, where its links to other pages do not work.
- Your first rule file teaches the engine, so it uses the courier game, [rules/couriers](../rules/couriers), where nothing comes from D&D.
  Change a rule is for a D&D table, so it uses D&D. Pick the game of an example by its reader.
  A homebrew name is invented, never taken from a book outside the SRD.
- A word means one thing in every page, as the [Glossary](https://github.com/g4solio/AnyRpg/wiki/Glossary) says.
  A step is a line under a value, so the sections of a tutorial are numbered, `## 1. The base layer`, not called steps.
- The voice: plain words, short sentences, an example before every rule, no filler. ASCII only, pictures too.
  Not "This powerful feature lets you seamlessly define conditional logic", but "A line of `sheet` can have an `if`."

## Printouts and pictures

The pages write `anyrpg` for `dotnet run --project src/AnyRpg.Cli --`, run from the repository folder,
and each page says so before it first uses it. After a build, `dotnet src/AnyRpg.Cli/bin/Debug/net10.0/anyrpg.dll` prints the same.

A printed block, in the Markdown of a page:

````
<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC -->
```
AC 17
  Base: Creature                     add 16  reads ArmorBase
  Fighter 1: Defense Fighting Style  add 1   reads WearingArmor
```
````

It is pasted from a run. The comment above it names the command, `anyrpg <rulebook folder> <character file> [value ...]`,
and any change the page made first: `<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC, with Chain Mail taken off -->`.
The comment is one line, however long: the test fails on one that goes on to the next line.
A block can leave lines out: a `...` line stands for them, and the sentence before the block says so.
A block can also be the first or the last lines of what is printed, when the sentence before it says so: "The sheet ends with:".

A picture, from Your first rule file, under the printout of Pace:

```
  Pace   3 --add 1--> 4 --at most 2--> 2
```

It is not output. It draws an idea in the program's words, with arrows, and has no comment.

A C# example is compiled and run before it is pasted, in a console program that references `src/AnyRpg.Rules`,
as [Using the engine from code](using-the-engine-from-code.md) sets one up.
What it prints gets a comment too: `<!-- printed by: dotnet run, in MySheet, with the Program.cs above -->`.

## Keeping it true

`dotnet test` checks every printout. [DocsTests](../tests/AnyRpg.Tests/DocsTests.cs) plays each page of the README, `docs/` and `wiki/`
in a copy of the repository, as a reader would: up to each `printed by` comment, it makes the changes the page made so far,
runs what the comment says, and compares what is printed with the page. A stale printout fails, named by its page and the line of its comment:

```
wiki/Getting-started.md, line 187: from line 191, the page has lines the program no longer prints there:
  |   AC                                 20
```

Under that, the message has what the program prints now: copy the new lines from it into the block.

- A block is a part of what is printed: it can start and end anywhere, and a `...` line stands for lines left out.
- A comment above words, not a block, is compared with the words: each line printed is in them, like a message quoted in a sentence.
  A sentence that says what the shipped rules give, like "`Fighter as first class` gives the whole hit die", has a `printed by` comment too,
  and its step names what the sentence relies on, as printed: `Quotes = ["Base: Fighter as first class"]`.
  The test looks for those in what is printed, not in the sentence: when one is gone, change the sentence and the step together.
- A C# example is built and run, as the Program.cs of a console program next to the AnyRpg folder, after the code of the page it needs.
  What it prints is compared with its printout. An example with no printout is compared with the comments at the end of its lines:
  `// 15` is a line it prints, and `// throws: ` the message it stops with. `DocsTests.Programs` holds those examples.

A comment that is only a command, like `anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC`, needs nothing more.
A comment that says what the page did first has a step in `DocsTests.Plays`, which does it in code:

```csharp
new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with Our Table, its Initiative line written Initative",
    (folder, _) => folder.Change(OurTable, "Initiative: { add: 1 }", "Initative: { add: 1 }")),
```

The steps of a page are played in order, each from where the one before left. So once a page has steps, every printout on it has one,
and a page and its steps change together: a new printout, a comment in other words, a file the page changes another way.
The test names the first step that no longer fits. A step takes the page's own YAML where it can, `page.Yaml(after: "## 3. A list")`,
so that the example a reader copies is the one that runs.

[rules/couriers](../rules/couriers) holds the three rule files that [Your first rule file](https://github.com/g4solio/AnyRpg/wiki/Your-first-rule-file) leaves.
[CourierTests](../tests/AnyRpg.Tests/CourierTests.cs) asserts the numbers that page and [How a sheet is worked out](https://github.com/g4solio/AnyRpg/wiki/How-a-sheet-is-worked-out) print,
so the rulebook, the test and the two pages change together.

A block copied from a file, like the picks of the sample fighter, has `<!-- copied from: characters/dnd5e/fighter.yml -->` above it.
No test reads those: after a change to a file, copy its blocks again.
Every C# example of Using the engine from code is built and run, but a new one only once it has a step or a place in `DocsTests.Programs`.
No test reads a comment at the end of a line of an example with a printout, like `// Versatile (1d10)` in Read the sheet:
after a change to `src/`, check those by hand. These find them:

```
git grep -n --untracked "copied from:"
git grep -n --untracked '```csharp'
```

## Line endings

`git ls-files --eol wiki/Home.md` shows `i/lf`: git stores the page with LF. On Windows it may also show `w/crlf`:
git's `core.autocrlf` writes CRLF into the checkout, and a commit stores LF again.
After `git add`, a new page must show `i/lf` too.

## Publishing the wiki

The wiki is a git repository of its own, `https://github.com/g4solio/AnyRpg.wiki.git`, on branch `master`.
`wiki/` here is its source, and the only place a page is changed, by pull request.
On github.com only those who can push to the repository can edit the wiki, and they do not: the next publish would copy over it.

The Action [wiki.yml](../.github/workflows/wiki.yml) publishes the pages after each push to main that changes `wiki/`,
so a merged pull request reaches the wiki in a few minutes. It can also be started from the Actions tab.
It runs the docs test first, and publishes only if it passes: it does not wait for the build of [dotnet.yml](../.github/workflows/dotnet.yml),
and a page whose printouts the program no longer prints would reach every reader at once.
The copy is flat: `wiki/Home.md` becomes `Home.md`.
A page taken out of `wiki/` leaves the wiki too, and a push that changes no page commits nothing.
If a run fails, the Actions tab says why. Once that is fixed, start the Wiki workflow again there, on main, with Run workflow:
it runs wiki.yml as main has it now and publishes the pages of main.
A re-run of the failed run would run its old wiki.yml again, with the pages of its own push.

After a merge that changes the wiki, open https://github.com/g4solio/AnyRpg/wiki and check the sidebar, the footer,
the links between pages and the links into the repository.
