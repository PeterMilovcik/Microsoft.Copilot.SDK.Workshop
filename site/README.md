# Paper Kite participant site

The static field guide uses the participant Markdown for both reading and projection. There is no backend, API key, AI call, analytics, runtime package or CDN. A workshop participant needs only the generated site (or the Markdown offline) and the normal workshop prerequisites.

## Build and preview locally

From the repository root with Node.js 22 and npm, in a key-free shell:

```text
cd site
npm ci --ignore-scripts
npm run build
npm run preview
```

Open <http://127.0.0.1:4173/Microsoft.Copilot.SDK.Workshop/>. The preview binds loopback only and serves just the three built files at the project path. To choose a different port use `npm run preview -- 4174`. Rebuild after changes and refresh. Stop the preview with Ctrl+C.

Loopback previews omit **Read Markdown** because unpublished lessons can differ from `main`. Read the local Markdown in your checkout instead. Code and sample data links open the public GitHub repository.

Open `#03.2`, choose **Present** and ask for predictions. Space reveals the hint, then the counters, then hides them. Left/right move one checkpoint, F toggles fullscreen, `/` finds a topic. **Learn** returns to the same checkpoint. Share the hash URL; a reload starts with answers hidden. Shell, color, completion and last reading position use local storage for this browser and origin only.

For the browser checks, install the pinned Playwright test browser once if missing:

```text
npx playwright-core install chromium
npm test
```

These checks build the site and use a temporary loopback server. They do not run any workshop command, Docker, authentication or model inference.

## Maintain one lesson

Edit the relevant module README, `LIVE.md`, `HYBRID.md` or [guide.md](guide.md). Keep the title and duration on the first line of a lab. Use `## 03.2 | Question or action` for each checkpoint. Keep published IDs stable; append rather than renumber. The `chapters` allowlist in `build.mjs` controls grouping, order, filenames and standalone guide IDs. The root README, facilitator notes, checkout files and local outputs are not inputs. Repository code links open GitHub on `main`.

- Write a short, self-contained first paragraph. Say **before the command** if a failure is intentional, if real usage may cost, or if Docker is required. The title, this paragraph and an immediately following fenced command form the projection.
- Use a `text` fence for shared commands. Put equivalent `powershell` and `bash` fences next to one another in that order for the shell switch. Use `csharp`, `json` and `output` for examples and evidence.
- Put each hint or solution in a separate Markdown-compatible `<details>` with `<summary>` on the next line and a blank line before the answer. Its **first paragraph** is one explicit reveal. Keep longer code, tables and explanations below it for Learn. See [03 Tools](../modules/03-Tools/README.md).
- Link to the local participant file using a relative Markdown link. The build checks targets and redirects participant links to the appropriate checkpoint. Keep illustrations in the local HTML templates, referenced by ID in `illustrations`. Do not add an independent deck or copy files wholesale.
- Review everything in the allowlist, including answers and command samples: all included text is public to site readers and searchable. Never put credentials, private examples or instructor material in these sources. Inspect `dist` after the build. It must contain only `index.html`, `guide.css` and `guide.js`.

## Publish the participant site manually

The [project site](https://petermilovcik.github.io/Microsoft.Copilot.SDK.Workshop/) uses GitHub Actions as the Pages source (Settings → Pages → Build and deployment). A push alone does not deploy. Repository files and history are public, including the separate teaching guide; the participant artifact contains only the three static files.

1. Review the revision on `main`, including all participant text, links and assets. Run the local checks above.
2. In Actions → **Publish workshop** → **Run workflow**, select `main`. Alternatively run `gh workflow run pages.yml --repo PeterMilovcik/Microsoft.Copilot.SDK.Workshop --ref main` with an authorized account.
3. [The workflow](../.github/workflows/pages.yml) installs locked dependencies on Node 22, runs the build and Chromium checks, and uploads **only `site/dist`**. The separate `github-pages` deployment job has Pages write and OIDC permissions. Never publish the working tree or `site` itself.
4. Confirm the run succeeded and check the site signed out. Reload `#present/03.2`, reveal the hint and counters, switch to Learn and follow a source link. Check the handoff and repair boundary at `#present/07.3`.
