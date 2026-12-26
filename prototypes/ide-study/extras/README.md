# What is in extras

The material behind `../report.md` and `../index.html`, the rulebook studio report of 16 December 2026.

- `direction.md`: the long version of the direction, written before the prototype, with every decision table in full.
- `research/`: `people.md` (20 stories), `prior-art.md` (17 tools, with sources), `engine.md`, `tech.md`.
  - `research/spikes/schema`: the JSON Schema for rule files and character files, and the probes that ran it in the YAML
    language server. Roadmap step 2 builds on it.
  - `research/spikes/lsp`: a language server in C#, about 240 lines.
  - `research/spikes/webapp`: a local web app on the engine. Run steps are in the report, under "What the engine gives a tool".
  - `research/spikes/wasm`: the engine in the browser with Blazor WebAssembly.
  - `research/spikes/roundtrip`: YAML read and written back by YamlDotNet and by the JavaScript `yaml` library.
  - `research/spikes/cm-entry`: the CodeMirror entry and its bundle.
  - `research/spikes/engine-copy`: the copy of the engine the spikes build on, with its rules and one character.
- `concepts/`: `sheet-first`, `editor-first`, `map-first`, each with `concept.md`, its mockup pages and the work behind them.
- `mockups/`: `direction-home.html` and `direction-try.html`, the two screens of the direction, and their pictures.
- `house-rule-test/`: decision D3, "chain mail gives 17" with today's keywords. Its `README.md` says how to run it.
- `prototype-notes.md` and `run-log.txt`: the prototype's notes and its last full run. The prototype itself is on branch
  `feature/rulebook-ide-prototype`, commit `b64c46c`, folder `prototypes/partydiff`.

Left out: build output (`bin`, `obj`, DLLs, the CodeMirror bundle), downloaded npm packages (`node_modules`), browser profiles,
the spikes' `engine-copy`, and the 16 working copies of `rules/dnd5e` the concepts and spikes changed (each was `rules/dnd5e` at
`0a4f0ac` plus the edit its text describes; `house-rule-test` keeps its copy, so it still runs). `dotnet build` and
`npm install` bring the first two back.
