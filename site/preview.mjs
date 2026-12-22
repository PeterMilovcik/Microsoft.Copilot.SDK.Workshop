import { readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { fileURLToPath } from 'node:url';

const base = '/Microsoft.Copilot.SDK.Workshop/';
const types = new Map([['index.html', 'text/html'], ['guide.css', 'text/css'], ['guide.js', 'text/javascript']]);

export function preview(port = 0) {
  const server = createServer((request, response) => {
    const path = request.url.split('?')[0];
    const file = path.slice(base.length) || 'index.html';
    if (!path.startsWith(base) || !types.has(file)) return response.writeHead(404).end();
    response.writeHead(200, { 'Content-Type': `${types.get(file)}; charset=utf-8`, 'Cache-Control': 'no-store' });
    response.end(readFileSync(`dist/${file}`));
  });
  return new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(port, '127.0.0.1', () => {
      resolve({ server, url: `http://127.0.0.1:${server.address().port}${base}` });
    });
  });
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const { url } = await preview(Number(process.argv[2] || 4173));
  console.log(url);
}
