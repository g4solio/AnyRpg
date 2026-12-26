// Drives the YAML language server over stdio, as an editor would, to see what a JSON Schema gives a rule file.
// Usage: node probe-yamlls.mjs <yaml-language-server bin> <schema file> <rules folder> <cases folder>
import { spawn } from "node:child_process";
import { readFileSync, readdirSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { pathToFileURL } from "node:url";

const [serverBin, ruleSchema, characterSchema, casesFolder] = process.argv.slice(2);


const settings = {
  yaml: {
    validate: true, hover: true, completion: true, format: { enable: false },
    schemaStore: { enable: false }, kubernetesCRDStore: { enable: false },
    schemas: { [pathToFileURL(ruleSchema).href]: ["rule-*.yml"], [pathToFileURL(characterSchema).href]: ["character-*.yml"] },
  },
};

const server = spawn(process.execPath, [serverBin, "--stdio"], { stdio: ["pipe", "pipe", "inherit"] });
let buffer = Buffer.alloc(0);
let nextId = 1;
const pending = new Map();
const diagnostics = new Map();
const diagnosticWaiters = new Map();

function send(message) {
  const body = Buffer.from(JSON.stringify({ jsonrpc: "2.0", ...message }), "utf8");
  server.stdin.write(`Content-Length: ${body.length}\r\n\r\n`);
  server.stdin.write(body);
}
const request = (method, params) => new Promise((resolve) => { const id = nextId++; pending.set(id, resolve); send({ id, method, params }); });
const notify = (method, params) => send({ method, params });

server.stdout.on("data", (chunk) => {
  buffer = Buffer.concat([buffer, chunk]);
  for (;;) {
    const headerEnd = buffer.indexOf("\r\n\r\n");
    if (headerEnd < 0) return;
    const length = Number(/Content-Length: (\d+)/i.exec(buffer.slice(0, headerEnd).toString())[1]);
    if (buffer.length < headerEnd + 4 + length) return;
    const message = JSON.parse(buffer.slice(headerEnd + 4, headerEnd + 4 + length).toString("utf8"));
    buffer = buffer.slice(headerEnd + 4 + length);
    handle(message);
  }
});

function handle(message) {
  if (message.id !== undefined && message.method) {
    // A request from the server.
    let result = null;
    if (message.method === "workspace/configuration")
      result = message.params.items.map((item) => item.section === "yaml" ? settings.yaml : item.section === "[yaml]" ? {} : null);
    send({ id: message.id, result });
  } else if (message.id !== undefined) {
    pending.get(message.id)?.(message.result ?? message.error);
    pending.delete(message.id);
  } else if (message.method === "textDocument/publishDiagnostics") {
    diagnostics.set(message.params.uri, message.params.diagnostics);
    diagnosticWaiters.get(message.params.uri)?.(message.params.diagnostics);
  }
}

let version = 1;
function open(uri, text) {
  const got = new Promise((resolve) => diagnosticWaiters.set(uri, resolve));
  notify("textDocument/didOpen", { textDocument: { uri, languageId: "yaml", version: version++, text } });
  return Promise.race([got, new Promise((r) => setTimeout(() => r(diagnostics.get(uri) ?? []), 4000))]);
}
const show = (d) => `line ${d.range.start.line + 1}:${d.range.start.character + 1} ${d.message.replace(/\s+/g, " ").slice(0, 160)}`;

await request("initialize", { processId: process.pid, rootUri: null, workspaceFolders: null,
  capabilities: { workspace: { configuration: true }, textDocument: { hover: { contentFormat: ["markdown"] }, completion: { completionItem: { snippetSupport: true } } } } });
notify("initialized", {});
notify("workspace/didChangeConfiguration", { settings });
await new Promise((r) => setTimeout(r, 500));

for (const name of readdirSync(casesFolder)) {
  const file = join(casesFolder, name);
  const text = readFileSync(file, "utf8");
  const uri = pathToFileURL(file).href;
  const list = await open(uri, text);
  console.log(`-- ${name}`);
  for (const d of list) console.log(`  ${show(d)}`);
  if (list.length === 0) console.log("  (nothing reported)");
  // A line holding only "<<here>>" marks where to ask for completion; it is not in the text sent.
  const lines = text.split(/\r?\n/);
  const line = lines.findIndex((l) => l.includes("|"));
  if (line >= 0) {
    const character = lines[line].indexOf("|");
    const fixed = lines.map((l, i) => i === line ? l.replace("|", "") : l).join("\n");
    notify("textDocument/didChange", { textDocument: { uri, version: version++ }, contentChanges: [{ text: fixed }] });
    const completion = await request("textDocument/completion", { textDocument: { uri }, position: { line, character } });
    const items = completion?.items ?? [];
    console.log(`  completion at line ${line + 1}: ${items.length} items, e.g. ${items.slice(0, 8).map((i) => i.label).join(" | ")}`);
    const filtered = items.filter((i) => /Cleric|Monk 1$/.test(i.label)).slice(0, 6).map((i) => i.label);
    if (filtered.length) console.log(`  among them: ${filtered.join(" | ")}`);
  }
}
await request("shutdown", null);
notify("exit", null);
setTimeout(() => process.exit(0), 300);
