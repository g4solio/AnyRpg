// What the web workbench would vendor once: an editor with YAML colours, lint marks and completion hooks.
export { EditorView, basicSetup } from "codemirror";
export { yaml } from "@codemirror/lang-yaml";
export { linter, lintGutter } from "@codemirror/lint";
export { autocompletion } from "@codemirror/autocomplete";
export { hoverTooltip } from "@codemirror/view";
