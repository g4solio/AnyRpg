// Opens a page in a headless browser already started with --remote-debugging-port, waits until a selector shows,
// prints its text and the time it took, and saves a screenshot. Uses only what Node ships with.
// Usage: node cdp-shot.mjs <port> <url> <selector> <png out> [width] [height]
import { writeFileSync } from "node:fs";

const [port, url, selector, out, width = "1200", height = "700", script = ""] = process.argv.slice(2);
const target = await (await fetch(`http://127.0.0.1:${port}/json/new?about:blank`, { method: "PUT" })).json();
const socket = new WebSocket(target.webSocketDebuggerUrl);
await new Promise((resolve) => socket.addEventListener("open", resolve));

let id = 0;
const waiting = new Map();
socket.addEventListener("message", (event) => {
  const message = JSON.parse(event.data);
  if (message.id && waiting.has(message.id)) { waiting.get(message.id)(message); waiting.delete(message.id); }
});
const call = (method, params = {}) => new Promise((resolve) => { const n = ++id; waiting.set(n, resolve); socket.send(JSON.stringify({ id: n, method, params })); });

await call("Emulation.setDeviceMetricsOverride", { width: Number(width), height: Number(height), deviceScaleFactor: 1, mobile: false });
const started = Date.now();
await call("Page.navigate", { url });
let text = null;
while (Date.now() - started < 30000) {
  const result = await call("Runtime.evaluate", { expression: `document.querySelector(${JSON.stringify(selector)})?.innerText ?? null`, returnByValue: true });
  text = result.result?.result?.value;
  if (text) break;
  await new Promise((r) => setTimeout(r, 100));
}
console.log(`'${selector}' after ${Date.now() - started} ms: ${text}`);
if (script) { await call("Runtime.evaluate", { expression: script, awaitPromise: true }); await new Promise((r) => setTimeout(r, 1500)); }
const shot = await call("Page.captureScreenshot", { format: "png" });
writeFileSync(out, Buffer.from(shot.result.data, "base64"));
await call("Page.close");
socket.close();
process.exit(0);
