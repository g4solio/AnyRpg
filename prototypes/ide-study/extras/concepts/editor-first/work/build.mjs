// Fills the @@NAME@@ places of data/mockup.src.html with the YAML files of data/, writes mockup.html.
import { readFileSync, writeFileSync } from "node:fs";
const dir = process.argv[2];
let html = readFileSync(`${dir}/data/mockup.src.html`, "utf8");
const map = { CLERIC: "src-cleric.yml", BASE: "src-base.yml", ARMOR: "src-armor-79.yml", ITEMS: "src-items.yml", FIGHTER: "src-fighter.yml" };
for (const [k, f] of Object.entries(map)) {
  const text = readFileSync(`${dir}/data/${f}`, "utf8").replace(/\r\n/g, "\n");
  if (text.includes("</script")) throw new Error(f);
  html = html.replace(`@@${k}@@`, "\n" + text);
}
if (/@@[A-Z]+@@/.test(html)) throw new Error("left: " + html.match(/@@[A-Z]+@@/)[0]);
writeFileSync(`${dir}/mockup.html`, html);
console.log("mockup.html", html.length);
