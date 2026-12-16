// Writes two schemas that know the names of one rulebook, as `myrpg schema <rulebook>` could:
// a rule-file schema that suggests layer names (examples: suggested, never refused),
// and a character-file schema that refuses a name the rulebook does not have (enum).
// Usage: node generate-named-schemas.mjs <yaml package entry> <rulebook folder> <rule schema in> <out folder>
import { readFileSync, readdirSync, statSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

const [yamlEntry, rulebook, ruleSchemaIn, outFolder] = process.argv.slice(2);
const YAML = await import(pathToFileURL(yamlEntry).href);

const files = (folder) => readdirSync(folder).flatMap((name) => {
  const path = join(folder, name);
  return statSync(path).isDirectory() ? files(path) : /\.ya?ml$/.test(name) ? [path] : [];
});

const layers = new Set(), groups = new Set(), values = new Set(), asking = new Set();
const sheetKeys = (content) => Object.keys(content?.sheet ?? {}).forEach((v) => values.add(v));
const content = (layerName, c) => {
  if (!c) return;
  sheetKeys(c);
  if (c.choose) asking.add(layerName);
  Object.keys(c.adds_to ?? {}).forEach((g) => groups.add(g));
};

for (const file of files(rulebook))
  for (const doc of YAML.parseAllDocuments(readFileSync(file, "utf8"))) {
    const layer = doc.toJS();
    if (!layer?.name) continue;
    // A class written level by level is no layer itself, only its levels are; a table that follows a value is one.
    if (!layer.levels || layer.follows) layers.add(layer.name);
    [layer.groups ?? []].flat().forEach((g) => groups.add(g));
    [layer.counts ?? []].flat().forEach((v) => values.add(v));
    if (layer.levels) {
      const numbers = Object.keys(layer.levels).map(Number);
      const written = layer.follows ? numbers : Array.from({ length: Math.max(...numbers) }, (_, i) => i + 1);
      for (const n of written) { layers.add(`${layer.name} ${n}`); content(`${layer.name} ${n}`, layer.levels[n]); }
    } else content(layer.name, layer);
    for (const [waitsFor, part] of Object.entries(layer.with ?? {})) content(`${layer.name} with ${waitsFor}`, part);
  }

const layerNames = [...layers].sort();
const offered = [...new Set([...layerNames, ...groups])].sort();

// The rule-file schema, with names suggested where a layer or a group is named.
const rule = JSON.parse(readFileSync(ruleSchemaIn, "utf8"));
const suggest = (list) => ({ type: ["string", "array"], examples: list, items: { type: "string", examples: list } });
rule.definitions.requires = { ...rule.definitions.requires, ...suggest(layerNames) };
rule.definitions.brings = { ...rule.definitions.brings, ...suggest(layerNames) };
rule.definitions.way.properties.from = { ...rule.definitions.way.properties.from, ...suggest(offered) };
delete rule.definitions.requires.$ref; delete rule.definitions.brings.$ref; delete rule.definitions.way.properties.from.$ref;
writeFileSync(join(outFolder, "rule-file.named.schema.json"), JSON.stringify(rule, null, 1));

// The character-file schema: here the rulebook does not change while the player writes, so a name it lacks is refused.
const layerName = { type: "string", enum: layerNames, errorMessage: "no layer of the rulebook has this name." };
const character = {
  $schema: "http://json-schema.org/draft-07/schema#",
  type: "object",
  additionalProperties: false,
  required: ["base"],
  properties: {
    base: { ...layerName, markdownDescription: "**base**: the name of the base layer. Always written." },
    about: { type: "object", additionalProperties: { type: ["string", "number"] }, markdownDescription: "**about**: what the player wrote about the character. No rule reads it." },
    values: {
      type: "object",
      markdownDescription: "**values**: the numbers the player typed in, by the name of the value.",
      propertyNames: { enum: [...values].sort(), errorMessage: "no layer of the rulebook gives this value." },
      additionalProperties: { type: "number" },
    },
    layers: { type: "array", items: layerName, markdownDescription: "**layers**: the layers the character got, in the order it got them." },
    picks: {
      type: "object",
      markdownDescription: "**picks**: the answers to choices: the layer that asks, then the name of the choice, then the layer picked or a list.",
      propertyNames: { enum: [...asking].sort(), errorMessage: "no layer of the rulebook with this name asks a choice." },
      additionalProperties: { type: "object", additionalProperties: { anyOf: [layerName, { type: "array", items: layerName }] } },
    },
  },
};
writeFileSync(join(outFolder, "character-file.named.schema.json"), JSON.stringify(character, null, 1));
console.log(`layers ${layerNames.length}, groups ${groups.size}, values ${values.size}, layers that ask ${asking.size}`);
