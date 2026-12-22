import { copyFileSync, existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { posix } from 'node:path';
import { Marked } from 'marked';

const repository = 'https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop/blob/main/';
const read = file => readFileSync(file, 'utf8').replaceAll('\r\n', '\n');
const escape = text => text.replaceAll('&', '&amp;').replaceAll('<', '&lt;')
  .replaceAll('>', '&gt;').replaceAll('"', '&quot;');

// Only these participant sources are read; never crawl the repository or follow a link as an include.
const chapters = [
  ['Start', 'Field guide', 'Before class'],
  ['Setup', 'Get the source', 'Before class'],
  ['Build', 'Build & ping', 'Before class'],
  ['Story', 'SHIP-50', 'Before class'],
  ['00', 'Preflight', 'Core', 'modules/00-Preflight/README.md'],
  ['01', 'First turn', 'Core', 'modules/01-FirstTurn/README.md'],
  ['02', 'Events', 'Core', 'modules/02-Events/README.md'],
  ['03', 'Tools', 'Core', 'modules/03-Tools/README.md'],
  ['04', 'Cold resume', 'Core', 'modules/04-Resume/README.md'],
  ['Break', 'Break & recovery', 'Core'],
  ['05', 'Tenants', 'Core', 'modules/05-Tenants/README.md'],
  ['06', 'Contracts', 'Core', 'modules/06-Contracts/README.md'],
  ['07', 'Factory A', 'Core', 'modules/07-Factory/README.md'],
  ['08', 'Factory B · Docker', 'Optional', 'modules/08-Docker/README.md'],
  ['09', 'Transfer', 'Optional', 'modules/09-Transfer/README.md'],
  ['10', 'SDK depth', 'Optional', 'modules/10-Depth/README.md'],
  ['07H', 'Hybrid 07', 'Optional', 'HYBRID.md'],
  ['Live', 'Provider setup', 'Reference', 'LIVE.md'],
  ['SDK', 'Concepts', 'Reference'],
  ['CLI', 'Commands', 'Reference'],
  ['Help', 'Troubleshooting', 'Reference'],
];
const destinations = new Map(chapters.filter(entry => entry[3]).map(([id, , , file]) => [file, `${id}.1`]));

function render(file, body) {
  const markdown = new Marked({
    renderer: {
      link({ href, tokens }) {
        if (!href.startsWith('https://')) {
          const target = posix.join(posix.dirname(file), href);
          if (!(destinations.has(target) || /^(modules|src|tests|data|prompts)\/[\w./-]+\.(cs|txt)$/.test(target))
            || !existsSync(`../${target}`)) throw Error(`${file}: invalid participant link ${href}`);
          href = destinations.has(target) ? `#${destinations.get(target)}` : repository + target;
        }
        return `<a href="${escape(href)}">${this.parser.parseInline(tokens)}</a>`;
      },
      image() { throw Error(`${file}: image embeds are not supported`); },
      html({ text }) {
        if (!/^<details>\n<summary>[^<>]+<\/summary>\s*$|^<\/details>\s*$/.test(text))
          throw Error(`${file}: unexpected raw HTML ${text}`);
        return text;
      },
      code({ lang, text }) {
        const shell = ['powershell', 'bash'].includes(lang) ? ` data-shell="${lang}"` : '';
        const label = lang === 'text' && /^(git |dotnet |docker |pwsh )/.test(text) ? 'Terminal' : lang;
        return `<figure${shell}><figcaption>${escape(label)}</figcaption><pre><code>${escape(text)}</code></pre></figure>\n`;
      },
    },
  });
  return markdown.parse(body);
}

const lessons = [];
const guide = 'site/guide.md';
for (const [chapter, name, group, file = guide] of chapters) {
  const source = read(`../${file}`);
  const minutes = chapter === 'Break' ? 10 : source.match(/\((\d+) min/)?.[1];
  const sections = source.split(/^## /m).slice(1).filter(step => file !== guide || step.startsWith(`${chapter} | `));
  if (!sections.length || (!minutes && group !== 'Reference' && file !== guide)) throw Error(`Missing time or steps in ${file}`);
  for (const [i, section] of sections.entries()) {
    const [heading, ...body] = section.split('\n');
    const [id, title] = heading.split(' | ');
    if (id !== (file === guide ? chapter : `${chapter}.${i + 1}`) || !title) throw Error(`Invalid checkpoint: ${heading}`);
    const program = file === 'HYBRID.md' ? 'modules/07-Factory/Program.cs' :
      file.startsWith('modules/') ? posix.join(posix.dirname(file), 'Program.cs') : null;
    if (program && !existsSync(`../${program}`)) throw Error(`Missing ${program}`);
    lessons.push(`<template data-id="${id}" data-chapter="${chapter}" data-name="${escape(name)}"
      data-group="${group}" data-minutes="${minutes || ''}" data-source="${repository}${file}"
      ${program ? `data-code="${repository}${program}"` : ''}>
      <h1>${escape(title)}</h1>
      ${render(file, body.join('\n'))}
    </template>`);
  }
}

const assets = ['index.html', 'guide.css', 'guide.js'];
mkdirSync('dist', { recursive: true });
if (readdirSync('dist').some(path => !assets.includes(path))) throw Error('Unexpected files in site/dist. Inspect and remove them before building.');
writeFileSync('dist/index.html', read('index.html').replace('<!-- lessons -->', () => lessons.join('\n')));
for (const asset of assets.slice(1)) copyFileSync(asset, `dist/${asset}`);
console.log(`Built ${lessons.length} checkpoints in site/dist.`);
