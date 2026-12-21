# AnyRpg

AnyRpg works out a character sheet from the rules of a game and the decisions of a player.
The rules are plain YAML files that anyone can read and write. The engine that applies them is written in C#.
It began as a fork of [MyDnD](https://github.com/enrico9034/MyDnD), and it is no longer tied to one game.

## What it does

- A character is a stack of **layers**: a race, a class level, a feat, an armor. Each layer says what it does to the sheet.
- A character keeps what the player decided, never the sheet. The sheet is worked out again every time something changes:
  change a rule, and every saved character follows.
- Every number tells where it comes from. An armor class of 17 is 16 from chain mail and 1 from the Defense fighting style.
- What the character can do is listed in words, each with the layer that gives it: Second Wind, from Fighter 1.
- A **check** says what the rules ask, like "Strength is at most its maximum", which is 20 until something raises it.
  A check stops nothing: a fighter with Strength 21 still gets the whole sheet, and the check is listed under `Checks that fail`.
  The player and the table decide.

[[How a sheet is worked out|How-a-sheet-is-worked-out]] follows one sheet from its layers to its numbers.

## What it does not do

- It rolls no dice and plays no turns. The sheet shows the character as it is now:
  a condition, a rage or an armor is a layer the character has while it lasts.
- It has no editor and no graphical app. One console program, `anyrpg`, prints the sheet of a character kept in a file.

## The rulebooks

A rulebook is a folder of rule files: the rules of one game. Two come with AnyRpg:

- **D&D 5e**, from the SRD 5.1. [Its README](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md) says what it holds.
- **The courier game**, tiny and made up, for the tutorials: [rules/couriers](https://github.com/g4solio/AnyRpg/tree/main/rules/couriers).

## Where to start

- **You play or run a game**: [[Getting started|Getting-started]] prints your first sheet.
  Then [[Change a rule|Change-a-rule]] puts a house rule or a homebrew item on it.
- **You write the rules of a game**: [[Getting started|Getting-started]] gets the program running.
  Then [[Your first rule file|Your-first-rule-file]] writes a tiny game, and [[Writing a class|Writing-a-class]] gives it levels.
  Neither needs C#. Keep the [rule file reference](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md) at hand:
  it says what every keyword does.
- **You write C#**: [Using the engine from code](https://github.com/g4solio/AnyRpg/blob/main/docs/using-the-engine-from-code.md) loads a rulebook, keeps a character and reads its sheet.

A word you do not know is in the [[Glossary]].
A page you want to fix is in the [`wiki` folder](https://github.com/g4solio/AnyRpg/tree/main/wiki) of the repository: change it there, by pull request. The wiki is published from it, and cannot be edited here.
