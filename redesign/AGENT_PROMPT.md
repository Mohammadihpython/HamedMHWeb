You are redesigning my personal portfolio site. It is a Persian (RTL) site built with ASP.NET Core, Blazor and SQLite, with no external dependencies.

Read `docs/redesign/SPEC.md` and open `docs/redesign/prototype.html` and look at the images in `docs/redesign/` before changing anything. The spec decides behaviour; the prototype and images decide look. Rebuild them as Blazor components; do not copy the prototype's script or sample data into the app. If they conflict, follow the spec and tell me.

## First: inspect and plan (no code changes)
1. Find the Blazor render mode, project structure, data model, styling approach, routes and existing tests.
2. Run the site and take screenshots of every page at 390px and 1280px.
3. Write `docs/redesign/PLAN.md`: files to add, change and delete, migrations, risks, and anything in the spec that does not fit this codebase (especially the request trace with this render mode).
4. Stop and wait for my approval.

## Then build in phases, one commit each
1. Tokens, self-hosted fonts, light/dark theme, RTL and bidi base.
2. Header, bottom tabs, footer, shared `Chip`, `ProjectCard`, `PostCard`.
3. Bug table in spec section 2.
4. Data migration and admin fields.
5. Home, projects, blog and post pages.
6. Command palette and FTS5 search.
7. Request trace.
8. Project detail, contact, status, stats, 404 and newsletter state pages.
9. Admin pages (first tell me what admin exists today and ask before adding authentication).
10. Accessibility, performance and responsive pass.

## Rules
- Work on a new branch. Do not push or deploy.
- Back up the SQLite database before any migration. Migrations must not drop or overwrite data.
- No new CDN, UI library or JS framework. Ask before adding any NuGet package.
- Do not invent content or metrics. Numbers and names in the mockups are samples. If a field is empty, hide the element and list it for me to fill in.
- Keep existing URLs, RSS, newsletter, stats API, status page and admin working.
- The trace endpoint must never expose SQL, parameters, IPs, headers or file paths.

## After each phase
Build with no new warnings, run tests, take screenshots at 390px and 1280px in both themes, compare them with the mockups, fix differences, then report in 5 lines or less: what changed, what you verified, what is still open.

Done means every item in spec section 10 is checked, with evidence.
