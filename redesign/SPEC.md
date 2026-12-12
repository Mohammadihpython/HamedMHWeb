# Portfolio redesign spec: "The site is a running system"

Reference: `prototype.html` (open in a browser; routes are `#home`, `#blog`, ...) and the images `01-public-desktop.png`, `02-system-desktop.png`, `03-admin-desktop.png`, `04-mobile.png`. Where this version differs from the first mockups, the prototype wins.
Images show layout and style. All names of companies, projects, dates, view counts and timings in them are sample content. Real content comes from the database.

## 1. Goals and limits
- Persian, RTL, mobile first. Dark and light themes.
- Keep ASP.NET Core, Blazor and SQLite. No external runtime dependencies: no CDN, no UI kit, self-hosted fonts.
- Keep existing URLs, admin features, RSS, newsletter, stats API and status page.
- One memorable element (the request trace). Everything else stays quiet.

## 2. Bugs to fix (seen in current screenshots)
| # | Problem | Fix |
|---|---|---|
| 1 | Home carousels clip cards on both sides | Remove carousels; use vertical stack / grid |
| 2 | Arrow icon overlaps tag badge and code icon on cards | Remove arrow; whole card is one link |
| 3 | Markdown (`#`, `=`) leaks into titles and excerpts | Render to plain text (Markdig `ToPlainText`) before truncating; strip leading `#` from stored titles |
| 4 | `C#` shows as `#C`, `now-102` and log dates are scrambled | Wrap Latin/code/numbers in `<bdi>` or `dir="ltr"` |
| 5 | Same project is "بایگانی" on home and "فعال" on list | One status source, one `ProjectCard` component |
| 6 | Empty project renders as a blank card | Require title and description to publish; hide invalid records |
| 7 | "همه" chip text is off centre | One `Chip` component with flex centring |
| 8 | Tag `fotnet` looks like a typo of `dotnet` | Owner to confirm, then rename in data |

## 3. Design tokens
| Token | Dark | Light | Use |
|---|---|---|---|
| `--bg` | #0F1B33 | #F2F5FB | page |
| `--surface` | #172645 | #FFFFFF | cards |
| `--surface-2` | #1E3054 | #E8EEF9 | chips, secondary buttons |
| `--line` | #2C416B | #CFDAEE | borders |
| `--text` | #EDF2FB | #12203D | text |
| `--muted` | #9DB0D3 | #4E6189 | secondary text |
| `--web` | #6FA8FF | #1F63D6 | web layer, links, primary button |
| `--data` | #FFB35C | #A85A00 | data layer |
| `--ok` | #4FD8B0 | #0A7359 | healthy, active |
| `--ui` | #B79CFF | #6A45C9 | language / rendering |

Layer colours carry meaning and are the same in the trace, skills and project diagrams. Never use colour alone; always keep the text label.

Type: Vazirmatn variable (UI), JetBrains Mono (code, timings, tech names). Sizes: 12, 14, 17, 24, 32, 44 (hero mobile), 66 (hero desktop). Body line height 2.
Radius: 8 chips, 12 buttons and inputs, 18 cards. Spacing: multiples of 4; page gutter 20 mobile, 56 desktop; content max width 1200; article measure 70ch.

## 4. Layout
- Mobile: header (avatar, name, search, theme) and a fixed bottom tab bar (خانه، پروژه‌ها، وبلاگ، تماس) replacing the hamburger. Add `env(safe-area-inset-bottom)` padding so nothing hides behind it.
- Desktop (≥900px): top navigation, no tab bar. Hero is two columns: text on the right, trace on the left.
- Breakpoints: 600 (two-column posts), 900 (desktop), 1200 (max width).

## 5. Pages
**Home**, in order: hero, request trace, tools by layer (زبان / وب / داده), career timeline, up to 3 featured projects, 2 latest posts, one closing card (contact + newsletter). Footer keeps GitHub, LinkedIn, RSS, status, stats API.

**Blog**: search field (`/` focuses it), tag chips with counts, newest post featured with its first code block (max 8 lines, omit if none), then posts grouped by Persian year. Each shows tag, reading time, views, title, 2-line excerpt.

**Post**: reading progress bar, title, meta, table of contents from h2/h3, code blocks with copy button and server-side highlighting (LTR), previous/next links.

**Projects**: status filter (همه / فعال / بایگانی), cards with architecture diagram, title, description, tech chips, status. "See all on GitHub" button.

**Command palette**: `Ctrl/⌘+K` or header button. Searches posts and projects, plus commands (change theme, go to page). Arrows, Enter, Esc; focus trapped and returned on close.

## 6. Signature feature: live request trace
Shows real server timings of the page request. No invented numbers.
- Instrument with `System.Diagnostics.ActivitySource` and an `ActivityListener`: request, routing, cache lookup, EF Core commands, Razor render.
- Keep the last 200 traces in memory, keyed by trace id, 5 minute expiry. The page embeds its trace id; a small script fetches `GET /api/trace/{id}` after load (total time is only known once the response ends).
- Response: `{ status, totalMs, spans: [{ name, kind, startMs, durationMs, explanation }] }`, `kind` = web | data | ui | ok.
- Public data is allow-listed: no SQL text, parameters, paths on disk, IPs or headers. Rate limit the endpoint.
- Show only spans that happened (cache hit means no database spans).
- Tap or Enter on a row opens a one-line Persian explanation.
- Waterfall is LTR inside the RTL page. Bars grow once on first view (600ms); none with `prefers-reduced-motion`.
- If the fetch fails or the trace expired, hide the panel without leaving a gap.

## 7. Data changes (EF Core migration, non-destructive)
- `Project`: `Status`, `IsFeatured`, `DiagramNodes` (JSON: `[{label, kind}]`, 2 to 4 nodes; no diagram if empty), `TechTags`.
- `Skill`: `Layer` (Language, Web, Data).
- `Post`: `Excerpt`, `ReadingMinutes` (computed on save).
- Search: SQLite FTS5 over posts and projects, normalising ي→ی, ك→ک, ZWNJ and Persian/Arabic digits.
- Admin forms get inputs for every new field.

## 8. Components
`AppHeader`, `BottomTabs`, `Hero`, `RequestTrace`, `SkillLayers`, `Timeline`, `ProjectCard`, `ArchDiagram`, `PostCard`, `Chip`, `ContactCard`, `CommandPalette`, `ThemeToggle`. Use CSS isolation (`.razor.css`), tokens in one global file, CSS logical properties (`margin-inline-start`).

## 9. States
- Empty search: "چیزی پیدا نشد. عبارت کوتاه‌تری امتحان کنید." with a clear button.
- Newsletter: inline success "عضو شدید" and a specific error for invalid or duplicate email.
- Hide any home section with no data.
- Blazor reconnect UI (if Server mode) styled and in Persian.

## 10. Quality bar (acceptance)
- No horizontal scroll at 360, 390, 768, 1280px.
- WCAG 2.1 AA contrast, visible focus, touch targets ≥44px, full keyboard use.
- Lighthouse mobile ≥90 for performance and accessibility.
- Content readable without JavaScript; JS only for theme, palette, trace, progress, copy.
- Theme follows system, choice saved, no flash on load.
- All bugs in section 2 verified fixed.

## 11. Out of scope
Changing framework or database, comments, analytics providers, rewriting post content.

## 12. All pages (v2)
| Route in prototype | Page | Key behaviour |
|---|---|---|
| home | Home | Dot-grid hero, trace, status strip (health, last release, 30-day views) linking to status and stats |
| blog | Blog | Search (`/`), tag filter, empty state, popular posts, newsletter |
| post | Post | Sticky table of contents (top on mobile), progress bar, callouts, inline diagrams, copy link, related posts |
| projects | Projects | Status filter, diagrams |
| project | Project detail | Full diagram (vertical on phones), problem, solution, code, decision table, result, related post |
| contact | Contact | Name, email, subject, message; server validation, honeypot field, rate limit, success text |
| status | Status | 60-day bars per component, incident list, from real health checks |
| stats | Stats | Totals, daily views, top posts, public API sample; aggregate data only, no tracking cookies |
| notfound | 404 | Home and search actions; return real HTTP 404 |
| newsletter | Newsletter states | Confirmed, unsubscribe (POST only), expired link |
| login, admin, editor, manage, inbox | Admin | Dashboard with attention list, Markdown editor with live preview (same renderer as public, sanitised), content and project editing, messages, subscribers |

Also: command palette from any page; footer links to status, stats, newsletter and admin login.

### Data and security for new pages
- New data, only if it does not exist yet: `ContactMessage`, `Incident`, health check history, daily view counts, project detail fields (problem, solution, decisions, result).
- Admin routes require authorisation on the server, antiforgery on every form, and login lockout. If the site has no admin panel today, plan it as a separate phase and ask first.
- The popular-posts and stats numbers come from the database. Hide a block when there is no data.
- `project` result figures are written by the owner; never generate them.
