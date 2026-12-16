# House rules with today's keywords (decision D3)

Two ways to say "at our table, chain mail gives 17" with the keywords the engine has today.

    rules/           a copy of rules/dnd5e at commit ab108e3, plus two files in rules/homebrew:
      homebrew/house-rules.yml   Friday House Rules: a part on Chain Mail, ArmorBase at least 17
      homebrew/friday.yml        Friday Table: brings the book's Base and Friday House Rules
    party-listed/    Borin, Maren and Pip, each with "- Friday House Rules" under layers:
    party-base/      the same three with "base: Friday Table", and nothing added under layers:

Run from the repository folder (C:\Code\MyRpg) with the .NET 10 SDK, where HERE is this folder:

    dotnet run --project src/MyRpg.Cli -- HERE/rules HERE/party-listed/borin.yml AC
    dotnet run --project src/MyRpg.Cli -- HERE/rules HERE/party-base/borin.yml AC
    dotnet run --project src/MyRpg.Cli -- HERE/rules HERE/party-base/borin.yml ArmorBase

What it printed on 16 December 2026, with main at ab108e3:

- Borin: AC 18 (17 with the book alone). Sister Maren: AC 19 (18). Pip, in leather: AC 14, no change.
- ArmorBase 17: "Chain Mail at least 16" and "Friday House Rules with Chain Mail at least 17", both in the trace.
- The two parties print the same sheets, line for line. Only the trace of AC names its first step
  "Friday Table: Base" instead of "Base".
