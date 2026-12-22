const $ = selector => document.querySelector(selector);
const lessons = [...document.querySelectorAll('template[data-id]')];
const byId = new Map(lessons.map(item => [item.dataset.id, item]));
const title = item => item.content.querySelector('h1').textContent;
const localPreview = ['localhost', '127.0.0.1', '[::1]'].includes(location.hostname);
let current, presenting, reveals, phase;

function notice(text) {
  $('#notice').textContent = text;
}

const state = { done: [], shell: 'powershell', dark: false };
const key = 'paper-kite-guide-v1';
try {
  const saved = JSON.parse(localStorage.getItem(key));
  if (Array.isArray(saved?.done)) state.done = saved.done.filter(id => byId.has(id));
  if (saved?.shell === 'bash') state.shell = 'bash';
  state.dark = saved?.dark === true;
  if (byId.has(saved?.last)) state.last = saved.last;
} catch {
  notice('Saved preferences unavailable. Progress will be kept for this visit.');
}
function save() {
  try {
    localStorage.setItem(key, JSON.stringify(state));
  } catch {
    notice('Local storage unavailable. Progress will be kept for this visit.');
  }
}
function link(id, stage = presenting) {
  return `#${stage ? 'present/' : ''}${id}`;
}
function make(tag, text, parent) {
  const node = document.createElement(tag);
  node.textContent = text;
  parent.append(node);
  return node;
}

function navigation() {
  const nav = $('#chapters');
  nav.replaceChildren();
  let group, chapter, section;
  for (const { dataset, content } of lessons) {
    const { id, name } = dataset;
    if (group !== dataset.group) {
      group = dataset.group;
      make('h2', group === 'Core' ? 'Core · 3 hours' : group, nav);
    }
    const single = id === dataset.chapter;
    if (single) {
      section = nav;
    } else if (chapter !== dataset.chapter) {
      chapter = dataset.chapter;
      section = make('details', '', nav);
      section.open = chapter === current.dataset.chapter;
      const summary = make('summary', '', section);
      make('b', chapter, summary);
      make('span', name, summary);
      make('small', dataset.minutes ? `${dataset.minutes}m` : '', summary);
    }
    const anchor = make('a', '', section);
    anchor.href = link(id, false);
    if (!single) make('b', id, anchor);
    make('span', single ? name : content.querySelector('h1').textContent, anchor);
    if (id === 'Break') make('small', '10m', anchor);
    if (id === current.dataset.id) anchor.setAttribute('aria-current', 'step');
    if (state.done.includes(id)) make('strong', '✓', anchor);
  }
  const core = lessons.filter(item => item.dataset.group === 'Core' && item.dataset.id !== 'Break');
  const complete = core.filter(item => state.done.includes(item.dataset.id)).length;
  make('p', `Core: ${complete} of ${core.length} done · This browser only`, nav);
  nav.querySelector('[aria-current]')?.scrollIntoView({ block: 'nearest' });
}

function shellChoice() {
  document.querySelectorAll('article [data-shell]').forEach(node => {
    const active = node.dataset.shell === state.shell;
    if (node.tagName === 'BUTTON') node.setAttribute('aria-pressed', active);
    else node.hidden = !active;
  });
}
function commands() {
  for (const figure of document.querySelectorAll('article figure')) {
    const caption = figure.querySelector('figcaption');
    if (figure.dataset.shell) {
      caption.replaceChildren();
      for (const shell of ['powershell', 'bash']) {
        const button = make('button', shell === 'bash' ? 'Bash' : 'PowerShell', caption);
        button.dataset.shell = shell;
        button.onclick = () => {
          state.shell = shell;
          shellChoice();
          save();
          const pair = shell === 'bash' ? figure.nextElementSibling : figure.previousElementSibling;
          const selected = figure.hidden ? pair : figure;
          selected.querySelector('button[aria-pressed="true"]').focus({ preventScroll: true });
        };
      }
    }
    if (caption.textContent === 'output') continue;
    const copy = make('button', 'Copy', caption);
    copy.className = 'copy';
    copy.onclick = async () => {
      const code = figure.querySelector('code');
      try {
        await navigator.clipboard.writeText(code.textContent);
        copy.textContent = 'Copied';
      } catch {
        window.getSelection().selectAllChildren(code);
        copy.textContent = 'Selected: copy manually';
      }
      setTimeout(() => copy.textContent = 'Copy', 2200);
    };
  }
  shellChoice();
}

function showPhase() {
  const article = $('article');
  article.querySelector('.answer')?.remove();
  article.classList.toggle('revealed', phase > 0);
  if (phase) {
    const answer = make('section', '', article);
    answer.className = 'answer';
    answer.setAttribute('aria-live', 'polite');
    make('b', reveals[phase - 1].querySelector('summary').textContent, answer);
    answer.append(reveals[phase - 1].querySelector('p').cloneNode(true));
  }
  $('#reveal').textContent = phase === reveals.length ? 'Hide answer' : `Reveal ${phase + 1} / ${reveals.length}  ·  Space`;
}

function stage(content) {
  const lead = content.querySelector('p');
  $('article').append(content.querySelector('h1'), lead.cloneNode(true));
  const command = lead.nextElementSibling;
  if (command?.matches('figure')) {
    const bash = command.nextElementSibling;
    $('article').append(command);
    if (bash?.dataset.shell === 'bash') $('article').append(bash);
  }
  reveals = [...content.querySelectorAll('details')];
  phase = 0;
  $('#reveal').hidden = !reveals.length;
  showPhase();
}

function illustrations(id) {
  const diagram = { Start: 'bench', '03.2': 'gates', '06.1': 'carts', '07.1': 'carts', '07.3': 'handoffs', '07.4': 'checks' }[id];
  const lead = $('article>p');
  if (diagram) lead.after($(`#${diagram}`).content.cloneNode(true));
  if (id === 'Start' && !presenting) {
    const actions = make('div', '', $('article'));
    actions.className = 'start';
    lead.after(actions);
    const resume = state.last && state.last !== 'Setup';
    const go = make('a', resume ? `Continue ${state.last} →` : 'Start setup →', actions);
    go.className = 'action';
    go.href = link(state.last || 'Setup');
    make('a', resume ? 'Review setup' : 'Choose a provider', actions).href = link(resume ? 'Setup' : 'Live.1');
  }
}

function progress() {
  const done = state.done.includes(current.dataset.id);
  $('#done').setAttribute('aria-pressed', done);
  $('#done').textContent = done ? '✓ Completed' : 'Mark done';
  navigation();
}
function setNav(open) {
  $('#menu').setAttribute('aria-expanded', open);
  $('#chapters').hidden = !open;
}
const narrow = matchMedia('(max-width: 960px)');
let collapsed = false;
function syncNav() {
  setNav(!presenting && !narrow.matches && !collapsed);
}
narrow.onchange = syncNav;
$('#menu').onclick = () => {
  if (!narrow.matches) collapsed = !collapsed;
  setNav($('#chapters').hidden);
  if (!$('#chapters').hidden) $('nav [aria-current]')?.scrollIntoView({ block: 'nearest' });
};
$('#chapters').onclick = event => {
  if (event.target.closest('a') && narrow.matches) setNav(false);
};

function render() {
  const route = location.hash.slice(1);
  presenting = route.startsWith('present/');
  const id = route.replace(/^present\//, '');
  current = lessons.find(item => item.dataset.id.toLowerCase() === id.toLowerCase());
  if (id && !current) notice('Checkpoint not found. Use Find to locate a lesson.');
  current ??= lessons[0];
  const data = current.dataset;
  const index = lessons.indexOf(current);
  document.body.classList.toggle('stage', presenting);
  document.title = `${data.id} • ${title(current)} | Paper Kite`;
  $('#mode').textContent = presenting ? 'Learn' : 'Present';
  $('#mode').href = link(data.id, !presenting);
  $('.brand').href = link('Start');
  $('#number').textContent = data.id;
  $('#number').href = link(data.id);
  $('#context').textContent = `${data.group}  /  ${data.name}`;
  $('#time').textContent = data.minutes ? `${data.minutes} min${data.id === 'Break' ? '' : ' lab'}` : '';
  $('#prev').hidden = !index;
  $('#prev').href = link(lessons[index - 1]?.dataset.id || data.id);
  $('#prev').textContent = '← Back';
  $('#next').href = link((lessons[index + 1] || lessons[0]).dataset.id);
  const next = lessons[index + 1]?.dataset;
  $('#next').textContent = next ? `${next.group === 'Optional' && data.group === 'Core' ? 'Optional' : 'Next'}  ${next.id}  →` : 'Field guide';

  const content = current.content.cloneNode(true);
  $('article').replaceChildren();
  $('article').classList.remove('revealed');
  syncNav();
  if (presenting) {
    stage(content);
  } else {
    if (document.fullscreenElement) document.exitFullscreen();
    $('article').append(content);
    const sources = $('#sources');
    sources.replaceChildren();
    if (!localPreview) make('a', 'Read Markdown ↗', sources).href = data.source;
    if (data.code) make('a', 'Open Program.cs ↗', sources).href = data.code;
    if (data.group !== 'Reference' && data.id !== 'Start') {
      state.last = data.id;
      save();
    }
    progress();
  }
  illustrations(data.id);
  commands();
  $('main').focus({ preventScroll: true });
  window.scrollTo(0, 0);
}

$('#done').onclick = () => {
  const id = current.dataset.id;
  state.done = state.done.includes(id) ? state.done.filter(item => item !== id) : [...state.done, id];
  save();
  progress();
};
$('#reveal').onclick = () => {
  phase = (phase + 1) % (reveals.length + 1);
  showPhase();
};
function theme() {
  document.documentElement.classList.toggle('dark', state.dark);
  $('#theme').setAttribute('aria-pressed', state.dark);
}
$('#theme').onclick = () => {
  state.dark = !state.dark;
  theme();
  save();
};
$('#full').hidden = !document.fullscreenEnabled;
$('#full').onclick = async () => {
  try {
    if (document.fullscreenElement) await document.exitFullscreen();
    else await document.documentElement.requestFullscreen();
  } catch {
    notice('Fullscreen unavailable. Use your browser’s fullscreen command.');
  }
};

function search() {
  const query = $('#query').value.toLowerCase().trim();
  const matches = $('#matches');
  matches.replaceChildren();
  for (const item of lessons) {
    const { id, name } = item.dataset;
    const text = `${id} ${name} ${item.content.textContent}`.toLowerCase();
    if (text.includes(query)) make('a', `${id}  ·  ${title(item)}`, matches).href = link(id);
  }
  if (!matches.children.length) matches.textContent = 'No matches. Try a lab number or topic.';
}
$('#find').onclick = () => {
  $('#query').value = '';
  search();
  $('dialog').showModal();
  $('#query').focus();
};
$('#query').oninput = search;
$('#query').onkeydown = event => {
  if (event.key === 'Enter') $('#matches a')?.click();
  if (event.key === 'Escape') {
    event.preventDefault();
    $('dialog').close();
  }
};
$('#close').onclick = () => $('dialog').close();
$('#matches').onclick = event => {
  if (event.target.closest('a')) $('dialog').close();
};
document.addEventListener('keydown', event => {
  if ($('dialog').open || event.ctrlKey || event.altKey || event.metaKey) return;
  if (event.key === '/') {
    event.preventDefault();
    $('#find').click();
  }
  if (!presenting) {
    if (event.key === 'Escape' && narrow.matches) setNav(false);
    return;
  }
  if (event.key === 'ArrowRight') $('#next').click();
  if (event.key === 'ArrowLeft' && !$('#prev').hidden) $('#prev').click();
  if (event.key.toLowerCase() === 'f' && !$('#full').hidden) $('#full').click();
  if (event.key === ' ' && !event.target.closest('button,a')) {
    event.preventDefault();
    if (!event.repeat && reveals.length) $('#reveal').click();
  }
});
window.addEventListener('hashchange', render);
theme();
render();
