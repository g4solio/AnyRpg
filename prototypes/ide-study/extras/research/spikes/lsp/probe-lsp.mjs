// Drives the spike language server as an editor would, on a copy of the rules.
// Usage: node probe-lsp.mjs <server exe> <rulebook folder> <character file>
import { spawn } from "node:child_process";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

const [exe, rulebook, character] = process.argv.slice(2);
const server = spawn(exe, [rulebook, character], { stdio: ["pipe", "pipe", "inherit"] });
let buffer = Buffer.alloc(0), nextId = 1;
const pending = new Map(), published = [];
const send = (m) => { const b = Buffer.from(JSON.stringify({ jsonrpc: "2.0", ...m })); server.stdin.write(`Content-Length: ${b.length}\r\n\r\n`); server.stdin.write(b); };
const request = (method, params) => new Promise((r) => { const id = nextId++; pending.set(id, r); send({ id, method, params }); });
const notify = (method, params) => send({ method, params });
server.stdout.on("data", (chunk) => {
  buffer = Buffer.concat([buffer, chunk]);
  for (;;) {
    const end = buffer.indexOf("\r\n\r\n"); if (end < 0) return;
    const length = Number(/Content-Length: (\d+)/i.exec(buffer.slice(0, end).toString())[1]);
    if (buffer.length < end + 4 + length) return;
    const message = JSON.parse(buffer.slice(end + 4, end + 4 + length).toString("utf8"));
    buffer = buffer.slice(end + 4 + length);
    if (message.id !== undefined && !message.method) { pending.get(message.id)?.(message.result); pending.delete(message.id); }
    else if (message.method === "textDocument/publishDiagnostics") published.push(message.params);
    else if (message.id !== undefined) send({ id: message.id, result: null });
  }
});
const wait = (ms) => new Promise((r) => setTimeout(r, ms));

const file = join(rulebook, "classes", "cleric.yml");
const uri = pathToFileURL(file).href;
const text = readFileSync(file, "utf8");
const lines = text.split("\n");
const at = (needle, offset = 1) => { const line = lines.findIndex((l) => l.includes(needle)); return { line, character: lines[line].indexOf(needle) + offset }; };

await request("initialize", { processId: process.pid, rootUri: null, capabilities: {} });
notify("initialized", {});
let started = Date.now();
notify("textDocument/didOpen", { textDocument: { uri, languageId: "yaml", version: 1, text } });
await wait(1500);
console.log(`== opened classes/cleric.yml: ${published.filter((p) => p.diagnostics.length).length} files with mistakes`);

for (const [what, needle, offset] of [["Hover on the value WisdomMod", "WisdomMod", 3], ["Hover on the value HP", "HP: 5 * ClericLevel", 0], ["Hover on the layer 'Spell Slots' after brings", "brings: Spell Slots", 10]]) {
  started = Date.now();
  const hover = await request("textDocument/hover", { textDocument: { uri }, position: at(needle, offset) });
  console.log(`\n== ${what} (${Date.now() - started} ms)\n${hover?.contents?.value ?? hover}`);
}

for (const [what, needle, offset] of [["Definition of 'Spell Slots'", "brings: Spell Slots", 10], ["Definition of 'Cleric 1' in requires", "requires: Cleric 1", 12], ["Definition of the value ClericLevel", "5 * ClericLevel", 6]]) {
  const definition = await request("textDocument/definition", { textDocument: { uri }, position: at(needle, offset) });
  const d = Array.isArray(definition) ? definition[0] : definition;
  console.log(`\n== ${what}: ${d ? `${decodeURIComponent(d.uri).replace(/.*rules-work\//, "")}, line ${d.range.start.line + 1}` : "none"}`);
}

published.length = 0;
started = Date.now();
notify("textDocument/didChange", { textDocument: { uri, version: 2 }, contentChanges: [{ text: text.replace("8 + Proficiency + WisdomMod", "8 + Proficiency + WisdomMood").replace(/requires: Cleric 1\r?\n/, "requires: Clerik 1\n") }] });
while (!published.some((p) => p.diagnostics.length) && Date.now() - started < 5000) await wait(20);
console.log(`\n== After typing two typos (${Date.now() - started} ms):`);
for (const p of published) for (const d of p.diagnostics) console.log(`  ${decodeURIComponent(p.uri).replace(/.*rules-work\//, "")} line ${d.range.start.line + 1}: ${d.message}`);

await request("shutdown", null);
notify("exit", null);
setTimeout(() => process.exit(0), 300);
