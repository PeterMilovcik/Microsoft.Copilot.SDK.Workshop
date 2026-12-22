import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { chromium } from 'playwright-core';
import { preview } from './preview.mjs';

const files = readdirSync('dist').sort();
assert.deepEqual(files, ['guide.css', 'guide.js', 'index.html']);
for (const file of files) {
  const data = readFileSync(`dist/${file}`, 'utf8');
  assert.ok(!/facilitator|(?<!\w)\.workshop[/\\]|\.binlog|node_modules|[a-z]:\\Users\\|BEGIN .*PRIVATE KEY|gh[pousr]_\w{24,}|github_pat_\w{30,}|sk-[\w-]{32,}/i.test(data),
    `Review unexpected private content in ${file}`);
}

const browser = await chromium.launch();
const { server, url } = await preview();
try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 }, permissions: ['clipboard-read', 'clipboard-write'] });
  page.setDefaultTimeout(5000);
  const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('request', request => {
    if (!request.url().startsWith(url)) errors.push(`External request: ${request.url()}`);
  });
  const article = page.locator('article');
  for (const file of ['FACILITATOR.md', '.env', 'site/guide.md', 'tests/FactoryTests.cs']) {
    assert.equal((await page.request.get(url + file)).status(), 404);
  }
  await page.goto(url);
  await page.getByRole('link', { name: 'Start setup →' }).click();
  await page.waitForURL(`${url}#Setup`);
  await page.waitForSelector('article a[href$="/main.zip"]');
  assert.equal(await article.locator('pre').innerText(), 'git clone https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop.git\ncd Microsoft.Copilot.SDK.Workshop');
  await page.click('#next');
  await page.waitForURL(`${url}#Build`);
  await page.getByText('dotnet build Workshop.slnx', { exact: false }).first().waitFor();
  await page.goto(`${url}#03.2`);
  await page.reload();
  const steps = await page.evaluate(() => [...document.querySelectorAll('template[data-id]')].map(item => {
    const content = item.content;
    const pairs = [...content.querySelectorAll('figure[data-shell]')];
    return {
      id: item.dataset.id,
      chapter: item.dataset.chapter,
      group: item.dataset.group,
      commandsPaired: pairs.every(el => el.dataset.shell === 'powershell'
        ? el.nextElementSibling?.dataset.shell === 'bash'
        : el.previousElementSibling?.dataset.shell === 'powershell'),
      links: [item.dataset.source, item.dataset.code, ...[...content.querySelectorAll('a')].map(a => a.getAttribute('href'))].filter(Boolean),
    };
  }));
  const ids = steps.map(step => step.id);
  assert.equal(new Set(ids).size, ids.length);
  assert.deepEqual([...new Set(steps.filter(step => step.group === 'Core').map(step => step.chapter))],
    ['00', '01', '02', '03', '04', 'Break', '05', '06', '07']);
  assert.deepEqual([...new Set(steps.filter(step => step.group === 'Optional').map(step => step.chapter))],
    ['08', '09', '10', '07H']);
  const prefix = 'https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop/blob/main/';
  assert.equal(await page.getAttribute('#sources a', 'href'), `${prefix}modules/03-Tools/Program.cs`);
  for (const step of steps) {
    assert.ok(step.commandsPaired, `Mismatched shell commands in ${step.id}`);
    for (const href of step.links) {
      if (href.startsWith('#')) assert.ok(ids.includes(href.slice(1)), href);
      else if (href.startsWith(prefix)) assert.ok(existsSync(`../${href.slice(prefix.length)}`), href);
      else assert.equal(new URL(href).protocol, 'https:');
    }
  }
  assert.match(await article.innerText(), /Exit 1 is intentional/);
  assert.doesNotMatch(await article.innerText(), /0 authorized reads/);
  await page.click('.copy');
  assert.equal(await page.evaluate(() => navigator.clipboard.readText()), 'dotnet run --project modules/03-Tools -- --wrong-scope');
  await page.click('#mode');
  await page.waitForURL(`${url}#present/03.2`);
  await page.reload();
  await page.waitForSelector('.stage #reveal');
  await page.keyboard.press('f');
  await page.waitForFunction(() => !!document.fullscreenElement);
  await page.keyboard.press('f');
  await page.waitForFunction(() => !document.fullscreenElement);
  const sizes = await page.evaluate(() => ['h1', 'article>p'].map(selector => parseFloat(getComputedStyle(document.querySelector(selector)).fontSize)));
  assert.ok(sizes[0] >= 48 && sizes[0] <= 64 && sizes[1] >= 30 && sizes[1] <= 36);
  assert.doesNotMatch(await article.innerText(), /0 authorized reads/);
  await page.keyboard.press('Space');
  assert.match(await article.innerText(), /OnRequest/);
  await page.keyboard.press('Space');
  assert.match(await article.innerText(), /1 decision, 1 handler call, 0 authorized reads/);
  assert.equal(await page.evaluate(() => document.documentElement.scrollHeight), 720);
  await page.keyboard.press('ArrowRight');
  await page.waitForURL(`${url}#present/03.3`);
  await page.locator('#number').filter({ hasText: '03.3' }).waitFor();
  await page.keyboard.press('ArrowLeft');
  await page.waitForURL(`${url}#present/03.2`);
  await page.locator('#number').filter({ hasText: '03.2' }).waitFor();
  assert.doesNotMatch(await article.innerText(), /0 authorized reads/);
  await page.click('#mode');
  await page.waitForURL(`${url}#03.2`);
  await page.click('article details:last-of-type summary');
  assert.match(await article.innerText(), /0 authorized reads/);
  await page.click('#done');
  await page.click('#theme');
  await page.reload();
  assert.equal(await page.getAttribute('#done', 'aria-pressed'), 'true');
  assert.equal(await page.getAttribute('#theme', 'aria-pressed'), 'true');
  await page.click('#theme');
  await page.click('.brand');
  await page.locator('.start a').first().click();
  await page.waitForURL(`${url}#03.2`);
  await page.keyboard.press('/');
  await page.fill('#query', '03.1');
  await page.keyboard.press('Enter');
  await page.waitForURL(`${url}#03.1`);
  await page.locator('figure:visible button[data-shell="bash"]').first().click();
  await page.reload();
  await page.locator('figure:visible .copy').first().click();
  assert.equal(await page.evaluate(() => navigator.clipboard.readText()), 'bash run.sh 03 --scripted');
  await page.click('#find');
  await page.fill('#query', 'journal');
  assert.match(await page.innerText('#matches'), /01\.2/);
  await page.keyboard.press('Escape');
  await page.locator('figure:visible button[data-shell="powershell"]').first().click();
  await page.locator('figure:visible .copy').first().click();
  assert.equal(await page.evaluate(() => navigator.clipboard.readText()), '.\\run.ps1 03 -Scripted');

  await page.goto(`${url}#07.3`);
  await page.click('#mode');
  await page.waitForSelector('.stage .factory svg');
  assert.doesNotMatch(await article.innerText(), /Missing evidence stops/);
  await page.keyboard.press('Space');
  assert.match(await article.innerText(), /Missing evidence stops/);
  assert.ok(await page.locator('.factory svg').isVisible());
  await page.click('#mode');
  await page.waitForURL(`${url}#07.3`);

  for (const [width, height] of [[1440, 900], [1366, 768], [1280, 720], [720, 850], [375, 812]]) {
    await page.setViewportSize({ width, height });
    if (width === 375) {
      await page.goto(`${url}#03.1`);
      await page.click('#menu');
      await page.locator('nav a[href="#03.2"]').click();
      assert.equal(await page.locator('nav').isVisible(), false);
    }
    const problems = await page.evaluate(async ({ ids, repository }) => {
      const issues = [];
      const check = label => {
        const root = document.documentElement;
        if (root.scrollWidth > innerWidth) issues.push(`${label}: width ${root.scrollWidth}`);
        if (innerWidth >= 1280 && document.body.classList.contains('stage') && root.scrollHeight > innerHeight) {
          issues.push(`${label}: height ${root.scrollHeight}`);
        }
      };
      for (const prefix of ['', 'present/']) {
        for (const id of ids) {
          const hash = `#${prefix}${id}`;
          if (location.hash !== hash) await new Promise(resolve => {
            window.addEventListener('hashchange', resolve, { once: true });
            location.hash = hash;
          });
          if (document.querySelector('#number').textContent !== id) issues.push(`${hash}: wrong step`);
          for (const source of document.querySelectorAll(`main a[href^="${repository}"]`)) {
            if (source.pathname.endsWith('.md')) issues.push(`${hash}: remote Markdown in preview`);
          }
          document.querySelectorAll('article details').forEach(details => details.open = true);
          check(hash);
          if (prefix) {
            const reveal = document.querySelector('#reveal');
            const count = document.querySelector(`template[data-id="${id}"]`).content.querySelectorAll('details').length;
            for (let i = 0; i < count; i++) {
              reveal.click();
              check(`${hash} reveal ${i + 1}`);
            }
          }
        }
      }
      return issues;
    }, { ids, repository: prefix });
    errors.push(...problems.map(issue => `${width}: ${issue}`));
  }
  assert.deepEqual(errors, []);
  console.log(`${ids.length} checkpoints checked in both modes at five sizes. Navigation, commands, progress and local links passed.`);
} finally {
  await browser.close();
  server.close();
}
