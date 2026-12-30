// Serves Builds/Web, and nothing else, so a phone on the same network can play PIVOT.
//   node Tools/serve-web.js [address] [port]
const http = require("http"), fs = require("fs"), path = require("path");
const root = path.resolve(__dirname, "..", "Builds", "Web");
const address = process.argv[2] || "127.0.0.1", port = Number(process.argv[3] || 8090);
const types = { ".html": "text/html; charset=utf-8", ".js": "application/javascript", ".wasm": "application/wasm", ".data": "application/octet-stream" };

http.createServer((request, response) => {
  const fail = code => { response.writeHead(code); response.end(); };
  if (request.method !== "GET" && request.method !== "HEAD") return fail(405);
  let name;
  try { name = decodeURIComponent(request.url.split("?")[0]); } catch { return fail(400); }
  if (name.includes("\0")) return fail(400);
  const file = path.resolve(root, "." + (name === "/" ? "/index.html" : name));
  if (!file.startsWith(root + path.sep)) return fail(404);
  fs.stat(file, (error, info) => {
    if (error || !info.isFile()) return fail(404);
    const zipped = file.endsWith(".gz"), plain = zipped ? file.slice(0, -3) : file;
    const headers = { "Content-Type": types[path.extname(plain)] || "application/octet-stream", "Content-Length": info.size, "Cache-Control": "no-cache" };
    if (zipped) headers["Content-Encoding"] = "gzip";
    response.writeHead(200, headers);
    if (request.method === "HEAD") return response.end();
    fs.createReadStream(file).on("error", () => response.destroy()).pipe(response);
  });
}).listen(port, address, () => console.log(`PIVOT is at http://${address}:${port}`));
