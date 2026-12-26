# partydiff

A throwaway prototype. It answers one question before the rulebook studio is built:

> Is a before and after of whole sheets on a party, grouped by cause and helped by reach, enough for a DM to judge a
> change to the rules, with no sheet layout made for the game?

It takes a rulebook before and after one edit, and a party of characters, and writes what changed: first what to look
at, then one line per character, then each character's changes grouped by the step that caused them, then the rulebook
side (the lines of YAML, and which choices can offer each changed layer, before and after).

The answer, with the evidence, is in [RESULT.md](RESULT.md). The pages are in `out/`.

## Run it

From Git Bash, in this folder:

```
./run.sh
```

It needs the .NET 10 SDK, PowerShell 7 (`pwsh`) and Microsoft Edge, which this machine has. In order, it:

1. builds `MyRpg.slnx`, whose DLLs partydiff reads (it changes nothing in the engine);
2. makes the 8 cases with `make-cases.sh`: each is a copy of `rules/dnd5e` (or `rules/couriers`) before and after one edit;
3. builds partydiff and runs it on every case: `out/NN-name.txt` and `out/NN-name.html`;
4. replays every sheet with the console (`myrpg`) and checks each number is the same: `out/verify.txt`;
5. checks the code holds no D&D word (`check-words.sh`);
6. renders each page to `out/NN-name.png` at 1440x900 with headless Edge, and `out/NN-name-details.png` for the
   character cards (`render.ps1`).

One case alone: `dotnet partydiff/bin/Release/net10.0/partydiff.dll cases/03-proficiency-3 out`.
Where the time goes: `dotnet partydiff/bin/Release/net10.0/partydiff.dll --profile cases/03-proficiency-3`.

## What is here

| | |
|---|---|
| `partydiff/` | the program, about 2,400 lines of C#: `Engine.cs` reads the engine (and, by reflection, the list of layers and a character's stack), `BookDiff.cs` compares two rulebooks, `CharacterDiff.cs` two sheets, `Report.cs` decides what to say, `TextReport.cs` and `HtmlReport.cs` say it, `Verify.cs` checks it against `myrpg` |
| `party/` | the characters: Borin, Sister Maren, Pip and Ilwen for D&D, Wren for the couriers |
| `make-cases.sh` | the 8 edits, one block each, each checking the line it changes |
| `cases/` | per case: `case.md` (the title partydiff prints, then what to look for, which it never prints), `edit.diff`, `rules.txt`; the copies are made again on every run and not kept in git |
| `out/` | what partydiff wrote, and the PNGs |

No engine change, no NuGet or npm package, no server, no script in the pages.
