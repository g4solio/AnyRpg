// The same round trip with the JavaScript YAML library a browser front end would use: change one number, write back.
// Usage: node roundtrip-js.mjs <yaml package entry> <rule file>
import { readFileSync } from "node:fs";
import { pathToFileURL } from "node:url";
const [entry, file] = process.argv.slice(2);
const YAML = await import(pathToFileURL(entry).href);
const text = readFileSync(file, "utf8");
const docs = YAML.parseAllDocuments(text);
docs[0].setIn(["sheet", "Constitution", "add"], 4);
const after = docs.map((d) => d.toString({ lineWidth: 0, flowCollectionPadding: true })).join("");
const comments = (s) => s.split("\n").filter((l) => l.trimStart().startsWith("#")).length;
console.log(`comment lines before ${comments(text)}, after ${comments(after)}`);
const changed = text.replace(/\r\n/g, "\n").split("\n").map((l, i) => [l, after.split("\n")[i]]).filter(([a, b]) => a !== b);
console.log(`lines that differ: ${changed.length}`);
changed.slice(0, 5).forEach(([a, b]) => console.log(`  before: ${a}\n  after:  ${b}`));
