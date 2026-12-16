// Drives the YAML language server over stdio, as an editor would, to see what a JSON Schema gives a rule file.
// Usage: node probe-yamlls.mjs <yaml-language-server bin> <schema file> <rules folder> <cases folder>
import { spawn } from "node:child_process";
import { readFileSync, readdirSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { pathToFileURL } from "node:url";

const [serverBin, schemaFile, rulesFolder, casesFolder] = process.argv.slice(2);
const schemaUri = pathToFileURL(schemaFile).href;

const settings = {
  yaml: {
    validate: true, hover: true, completion: true, format: { enable: false },
    schemaStore: { enable: false }, kubernetesCRDStore: { enable: false },
    schemas: { [schemaUri]: ["*.yml", "**/*.yml", "*.yaml"] },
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
  return Promise.race([got, new Promise((r) => setTimeout(() => r(diagnostics.get(uri) ?? "no diagnostics sent"), 4000))]);
}

function files(folder) {
  return readdirSync(folder).flatMap((name) => {
    const path = join(folder, name);
    return statSync(path).isDirectory() ? files(path) : /\.ya?ml$/.test(name) ? [path] : [];
  });
}

const show = (d) => `line ${d.range.start.line + 1}:${d.range.start.character + 1} [${["", "error", "warning", "info", "hint"][d.severity]}] ${d.message.replace(/\s+/g, " ")}`;

await request("initialize", {
  processId: process.pid, rootUri: null, workspaceFolders: null,
  capabilities: {
    workspace: { configuration: true, didChangeConfiguration: { dynamicRegistration: true } },
    textDocument: {
      hover: { contentFormat: ["markdown", "plaintext"] },
      completion: { completionItem: { snippetSupport: true, documentationFormat: ["markdown"] } },
      publishDiagnostics: {},
    },
  },
  initializationOptions: {},
});
notify("initialized", {});
notify("workspace/didChangeConfiguration", { settings });
await new Promise((r) => setTimeout(r, 500));

// 1. Every real rule file: the schema must accept them all.
console.log("== Real rule files ==");
let clean = 0;
for (const file of files(rulesFolder)) {
  const result = await open(pathToFileURL(file).href, readFileSync(file, "utf8"));
  const list = Array.isArray(result) ? result : [];
  if (list.length === 0) clean++;
  else for (const d of list) console.log(`  ${relative(rulesFolder, file)} ${show(d)}`);
}
console.log(`  ${clean} of ${files(rulesFolder).length} files with no diagnostic`);

// 2. Broken cases, each a file of its own.
console.log("\n== Broken cases ==");
for (const file of files(casesFolder).filter((f) => !f.includes("probe-"))) {
  const result = await open(pathToFileURL(file).href, readFileSync(file, "utf8"));
  console.log(`-- ${relative(casesFolder, file)}`);
  for (const d of Array.isArray(result) ? result : []) console.log(`  ${show(d)}`);
  if (!Array.isArray(result) || result.length === 0) console.log("  (nothing reported)");
}

// 3. Hover and completion on a small file.
const probeFile = join(casesFolder, "probe-hover.yml");
const probeUri = pathToFileURL(probeFile).href;
const probe = readFileSync(probeFile, "utf8");
await open(probeUri, probe);
const lines = probe.split(/\r?\n/);
const at = (needle, offset = 0) => { const line = lines.findIndex((l) => l.includes(needle)); return { line, character: lines[line].indexOf(needle) + offset }; };

console.log("\n== Hover on 'at_least' ==");
const hover = await request("textDocument/hover", { textDocument: { uri: probeUri }, position: at("at_least", 2) });
console.log(JSON.stringify(hover?.contents ?? hover, null, 1).slice(0, 600));

console.log("\n== Hover on a value name inside a formula ('DexterityMod') ==");
const hover2 = await request("textDocument/hover", { textDocument: { uri: probeUri }, position: at("DexterityMod", 3) });
console.log(JSON.stringify(hover2?.contents ?? hover2, null, 1).slice(0, 400));

console.log("\n== Completion inside '{ }' of a sheet line ==");
const completion = await request("textDocument/completion", { textDocument: { uri: probeUri }, position: at("{ }", 2) });
console.log((completion?.items ?? completion ?? []).map((i) => i.label).join(", "));

console.log("\n== Completion on the indented line under 'Speed:' ==");
const speedLine = lines.findIndex((l) => l === "    ");
const completion3 = await request("textDocument/completion", { textDocument: { uri: probeUri }, position: { line: speedLine, character: 4 } });
console.log((completion3?.items ?? completion3 ?? []).map((i) => i.label).join(", "));

console.log("\n== Hover on 'requires' ==");
const hover3 = await request("textDocument/hover", { textDocument: { uri: probeUri }, position: at("requires", 2) });
console.log(JSON.stringify(hover3?.contents ?? hover3, null, 1).slice(0, 500));

console.log("\n== Completion on an empty line at the top level ==");
const emptyLine = lines.findIndex((l) => l === "");
const completion2 = await request("textDocument/completion", { textDocument: { uri: probeUri }, position: { line: emptyLine, character: 0 } });
console.log((completion2?.items ?? completion2 ?? []).map((i) => i.label).join(", "));

console.log("\n== Definition of 'Monk 1' in requires ==");
const definition = await request("textDocument/definition", { textDocument: { uri: probeUri }, position: at("Monk 1", 2) });
console.log(JSON.stringify(definition));

console.log("\n== Document symbols (outline) ==");
const symbols = await request("textDocument/documentSymbol", { textDocument: { uri: probeUri } });
const walk = (s, depth) => s.forEach((x) => { if (depth < 2) { console.log(`${"  ".repeat(depth + 1)}${x.name}`); walk(x.children ?? [], depth + 1); } });
walk(Array.isArray(symbols) ? symbols : [], 0);

await request("shutdown", null);
notify("exit", null);
setTimeout(() => process.exit(0), 300);
