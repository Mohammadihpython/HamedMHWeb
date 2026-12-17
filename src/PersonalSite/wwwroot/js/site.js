// Persian digits -------------------------------------------------------------
function faNum(n) {
    return String(n).replace(/\d/g, function (d) {
        return '\u06F0\u06F1\u06F2\u06F3\u06F4\u06F5\u06F6\u06F7\u06F8\u06F9'[d];
    });
}

// Mobile nav drawer -------------------------------------------------------------
function toggleMobileNav(btn) {
    var drawer = document.getElementById('mobile-drawer');
    if (!drawer) return;
    var open = drawer.classList.toggle('open');
    if (btn) btn.setAttribute('aria-expanded', open ? 'true' : 'false');
}
window.toggleMobileNav = toggleMobileNav;

// Mobile drawer: Esc + outside click close it and return focus to the toggle
document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    var d = document.getElementById('mobile-drawer');
    if (!d || !d.classList.contains('open')) return;
    d.classList.remove('open');
    var b = document.querySelector('.nav-toggle');
    if (b) { b.setAttribute('aria-expanded', 'false'); b.focus(); }
});
document.addEventListener('click', function (e) {
    var d = document.getElementById('mobile-drawer');
    if (!d || !d.classList.contains('open')) return;
    var inside = e.target.closest && (e.target.closest('#mobile-drawer') || e.target.closest('.nav-toggle'));
    if (!inside) {
        d.classList.remove('open');
        var b = document.querySelector('.nav-toggle');
        if (b) b.setAttribute('aria-expanded', 'false');
    }
});
document.addEventListener('click', function (e) {
    // close drawer when a link inside is clicked
    if (e.target.closest && e.target.closest('#mobile-drawer a')) {
        var d = document.getElementById('mobile-drawer');
        if (d) d.classList.remove('open');
        var b = document.querySelector('.nav-toggle');
        if (b) b.setAttribute('aria-expanded', 'false');
    }
});

// Admin panel mobile drawer ---------------------------------------------------
var __adminBackdropTimer = null;

function removeAdminBackdrop() {
    if (__adminBackdropTimer) { clearTimeout(__adminBackdropTimer); __adminBackdropTimer = null; }
    var bd = document.querySelector('.admin-drawer-backdrop');
    if (bd && bd.parentNode) bd.parentNode.removeChild(bd);
}

function closeAdminDrawer() {
    var side = document.getElementById('admin-side-drawer') || document.querySelector('.admin-side');
    if (side) {
        side.classList.remove('open');
        if (window.innerWidth <= 899) side.setAttribute('aria-hidden', 'true');
        else side.removeAttribute('aria-hidden');
    }
    var btn = document.querySelector('.admin-menu-toggle');
    if (btn) {
        btn.setAttribute('aria-expanded', 'false');
        btn.setAttribute('aria-label', 'باز کردن منو');
    }
    document.body.classList.remove('admin-drawer-open');
    var bd = document.querySelector('.admin-drawer-backdrop');
    if (bd) {
        bd.classList.remove('visible');
        if (__adminBackdropTimer) clearTimeout(__adminBackdropTimer);
        __adminBackdropTimer = setTimeout(removeAdminBackdrop, 250);
    }
}

function toggleAdminDrawer(btn) {
    var side = document.getElementById('admin-side-drawer') || document.querySelector('.admin-side');
    if (!side) return;
    var willOpen = !side.classList.contains('open');
    if (!willOpen) { closeAdminDrawer(); return; }

    if (__adminBackdropTimer) { clearTimeout(__adminBackdropTimer); __adminBackdropTimer = null; }
    side.classList.add('open');
    side.removeAttribute('aria-hidden');
    if (btn) {
        btn.setAttribute('aria-expanded', 'true');
        btn.setAttribute('aria-label', 'بستن منو');
    }
    document.body.classList.add('admin-drawer-open');

    var bd = document.querySelector('.admin-drawer-backdrop');
    if (!bd) {
        bd = document.createElement('div');
        bd.className = 'admin-drawer-backdrop';
        bd.setAttribute('aria-hidden', 'true');
        document.body.appendChild(bd);
        bd.addEventListener('click', closeAdminDrawer);
    }
    requestAnimationFrame(function () { bd.classList.add('visible'); });
}
window.toggleAdminDrawer = toggleAdminDrawer;
window.closeAdminDrawer = closeAdminDrawer;

// Close immediately (capture phase, before navigation/morphing). The old
// 200ms delay raced Blazor enhanced navigation: the layout re-rendered and
// the open drawer/backdrop came back. Also handles same-link taps.
document.addEventListener('click', function (e) {
    if (!e.target.closest) return;
    if (e.target.closest('.admin-menu-toggle')) return; // toggle handles itself
    if (e.target.closest('.admin-side a, .admin-side button, .admin-side form')) {
        closeAdminDrawer();
    }
}, true);

// Reset scroll lock / stale backdrop when the page is (re-)initialized.
// initPageScripts runs on first load AND every enhanced navigation.
function resetAdminDrawerOnNav() {
    closeAdminDrawer();
    removeAdminBackdrop();
}

// Esc closes the admin drawer
document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    var side = document.getElementById('admin-side-drawer') || document.querySelector('.admin-side');
    if (!side || !side.classList.contains('open')) return;
    closeAdminDrawer();
    var btn = document.querySelector('.admin-menu-toggle');
    if (btn) btn.focus();
});

// Rotating / resizing to desktop must not leave a fixed drawer + backdrop behind.
window.addEventListener('resize', function () {
    if (window.innerWidth > 899) resetAdminDrawerOnNav();
}, { passive: true });

// Theme -----------------------------------------------------------------------
// Default is LIGHT; only an explicit choice (stored in localStorage) makes it dark.
function storedTheme() {
    var t;
    try { t = localStorage.getItem('theme'); } catch (e) { t = null; }
    return (t === 'dark' || t === 'light') ? t : (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
}

function applyTheme(t) {
    document.documentElement.setAttribute('data-theme', t);
    var themeBtn = document.querySelector('.theme-toggle');
    if (themeBtn) themeBtn.setAttribute('aria-pressed', t === 'dark' ? 'true' : 'false');
    var meta = document.querySelector('meta[name="color-scheme"]');
    if (meta) meta.setAttribute('content', t === 'dark' ? 'dark light' : 'light dark');
    try { localStorage.setItem('theme', t); } catch (e) { /* private mode */ }
    // Toggle highlight.js themes
    var lightSheet = document.getElementById('hljs-light');
    var darkSheet = document.getElementById('hljs-dark');
    if (lightSheet && darkSheet) {
        lightSheet.disabled = (t === 'dark');
        darkSheet.disabled = (t === 'light');
    }
}

function toggleTheme() {
    applyTheme(document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark');
}
window.toggleTheme = toggleTheme;

// Delegated handlers survive Blazor enhanced-navigation DOM morphing,
// so they keep working on every page without any inline onclick attributes.
document.addEventListener('click', function (e) {
    if (e.target.closest && e.target.closest('.theme-toggle')) toggleTheme();
});

// Keep every open tab in sync when the theme changes in another one.
window.addEventListener('storage', function (e) {
    if (e.key === 'theme' && (e.newValue === 'dark' || e.newValue === 'light')) {
        document.documentElement.setAttribute('data-theme', e.newValue);
    }
});

// Smooth in-page anchors (TOC, comments) ----------------------------------------
// Fragment-only links must NOT reach Blazor's enhanced navigation: it resolves
// "#id" against the site root (landing you on the home page) and its click
// handler runs on the CAPTURE phase. So this handler is also registered with
// capture:true and BEFORE blazor.web.js loads — first capture handler wins.
document.addEventListener('click', function (e) {
    var link = e.target.closest ? e.target.closest('a[href^="#"]') : null;
    if (!link || link.getAttribute('href') === '#') return;

    var id = decodeURIComponent(link.getAttribute('href').slice(1));
    var target = document.getElementById(id);
    if (!target) return;

    e.preventDefault();
    e.stopImmediatePropagation(); // block blazor.web.js from enhancing this click
    var beh = (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) ? 'auto' : 'smooth';
    target.scrollIntoView({ behavior: beh, block: 'start' });
    if (target.tabIndex >= 0) { try { target.focus({ preventScroll: true }); } catch (err) { /* ignore */ } }
    try { history.replaceState(null, '', '#' + id); } catch (err) { /* ignore */ }
}, true); // capture phase — beats Blazor's own document-level handler

// Reading progress bar ----------------------------------------------------------
// The track is position:fixed under the topbar (see app.css), so it stays
// visible while scrolling instead of scrolling away with the content.
var __rpBound;

function initReadingProgress() {
    var bar = document.getElementById('reading-progress');
    if (!bar) return;

    if (__rpBound) window.removeEventListener('scroll', __rpBound);

    function updateProgress() {
        var doc = document.documentElement;
        var max = doc.scrollHeight - window.innerHeight;
        var pct = max > 0 ? Math.min(100, Math.max(0, (window.scrollY / max) * 100)) : 0;
        bar.style.width = pct.toFixed(1) + '%';
        var fill = document.querySelector('.bd-progress-fill');
        if (fill) fill.style.width = pct.toFixed(1) + '%';
        var pctEl = document.querySelector('.bd-progress-pct');
        var rounded = Math.round(pct);
        if (pctEl) pctEl.textContent = faNum(String(rounded)) + '٪';
        var card = document.querySelector('.bd-progress');
        if (card) card.setAttribute('aria-valuenow', String(rounded));
    }

    __rpBound = function () {
        requestAnimationFrame(updateProgress);
    };

    window.addEventListener('scroll', __rpBound, { passive: true });
    // Delay initial calculation to let Blazor finish rendering content
    requestAnimationFrame(function () {
        requestAnimationFrame(updateProgress);
    });
}

// Like / dislike voting -----------------------------------------------------------
// Server rules: click again = remove vote; opposite button = switch vote.
document.addEventListener('click', function (e) {
    var btn = e.target.closest ? e.target.closest('.vote-btn') : null;
    if (!btn) return;
    e.preventDefault();

    var slug = btn.getAttribute('data-slug');
    var vote = btn.getAttribute('data-vote');
    if (!slug || !vote) return;

    btn.disabled = true;
    fetch('/api/posts/' + encodeURIComponent(slug) + '/vote', {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
        body: 'action=' + encodeURIComponent(vote)
    })
        .then(function (r) {
            if (!r.ok) throw new Error('http ' + r.status);
            return r.json();
        })
        .then(function (d) {
            if (!d || !d.ok) return;

            var wrap = btn.closest('.votes');
            var likeBtn = wrap.querySelector('[data-vote="like"]');
            var dislikeBtn = wrap.querySelector('[data-vote="dislike"]');
            var likeEl = wrap.querySelector('.vote-like-count');
            var dislikeEl = wrap.querySelector('.vote-dislike-count');

            if (likeEl) likeEl.textContent = faNum(d.likes);
            if (dislikeEl) dislikeEl.textContent = faNum(d.dislikes);

            // yourVote: true = liked, false = disliked, null = no vote
            likeBtn.setAttribute('aria-pressed', d.yourVote === true ? 'true' : 'false');
            dislikeBtn.setAttribute('aria-pressed', d.yourVote === false ? 'true' : 'false');
            likeBtn.classList.toggle('active-vote', d.yourVote === true);
            dislikeBtn.classList.toggle('active-vote', d.yourVote === false);
        })
        .catch(function () { /* keep UI as-is on failure */ })
        .finally(function () { btn.disabled = false; });
});

// Newsletter signup (footer) ---------------------------------------------------------
async function subscribeNews(form) {
    var msg = form.parentElement.querySelector('.news-msg') || form.querySelector('.news-msg');
    var btn = form.querySelector('button');
    if (btn) btn.disabled = true;
    try {
        var res = await fetch('/api/newsletter', { method: 'POST', body: new FormData(form) });
        var data = await res.json().catch(function () { return { ok: false, message: '\u062E\u0637\u0627\u06CC \u0644\u062D\u0638\u06CC' }; });
        if (msg) {
            msg.textContent = data.message || '';
            msg.className = 'news-msg ' + (data.ok ? 'ok' : 'err');
        }
        if (data.ok) form.reset();
    } catch (err) {
        if (msg) { msg.textContent = '\u062E\u0637\u0627\u06CC \u0627\u062A\u0635\u0627\u0644'; msg.className = 'news-msg err'; }
    } finally {
        if (btn) btn.disabled = false;
    }
    return false; // prevent native submit
}
window.subscribeNews = subscribeNews;

// Live stats polling (stats page — plain fetch, no circuits) ---------------------------
var __statsTimer;

function setStat(sel, value) {
    var el = document.querySelector(sel);
    if (!el) return;
    var text = faNum(value);
    if (el.textContent !== text) {
        el.textContent = text;
        el.animate([{ opacity: .25 }, { opacity: 1 }], { duration: 400 });
    }
}

async function refreshStats() {
    try {
        var res = await fetch('/api/public/stats', { cache: 'no-store' });
        if (!res.ok) return;
        var s = await res.json();
        setStat('#stat-online', s.onlineNow);
        setStat('#stat-today', s.todayVisits);
        setStat('#stat-month-messages', s.monthMessages);
        setStat('#stat-api-ms', Math.round(s.avgApiMilliseconds));
    } catch (err) { /* ignore */ }
}

// KaTeX math rendering -----------------------------------------------------------
// Markdig's math extension converts $...$ and $$...$$ to
// <span class="math">...</span> and <div class="math">...</div>.
// This function finds those elements and renders them with KaTeX.
function renderMath() {
    if (typeof katex === 'undefined') return;

    document.querySelectorAll('.math').forEach(function (el) {
        // Skip if already rendered
        if (el.getAttribute('data-math-rendered') === '1') return;

        var tex = el.textContent || '';
        var isDisplay = el.tagName === 'DIV' || el.classList.contains('display');
        try {
            katex.render(tex, el, {
                displayMode: isDisplay,
                throwOnError: false,
                strict: false
            });
            el.setAttribute('data-math-rendered', '1');
        } catch (e) {
            // Leave the original text visible on error
        }
    });
}
window.renderMath = renderMath;

// Per-page init ------------------------------------------------------------------------
// Runs on first load AND after every Blazor enhanced navigation, because
// DOMContentLoaded never fires again for client-side page transitions.
// The stored theme is re-applied here too, so a navigation can never flip it.
function initPageScripts() {
    applyTheme(storedTheme());
    resetAdminDrawerOnNav();

    if (document.getElementById('reading-progress')) initReadingProgress();

    if (document.getElementById('stat-online')) {
        refreshStats();
        if (__statsTimer) clearInterval(__statsTimer);
        __statsTimer = setInterval(refreshStats, 30000);
    }

    if (document.getElementById('home-stat-visits')) {
        refreshHomeStats();
        if (__homeStatsTimer) clearInterval(__homeStatsTimer);
        __homeStatsTimer = setInterval(refreshHomeStats, 30000);
    }

    // KaTeX math rendering
    renderMath();

    // Syntax highlighting for blog post code blocks
    if (document.querySelector('.markdown-body') && typeof hljs !== 'undefined') {
        document.querySelectorAll('.markdown-body pre code').forEach(function (block) {
            hljs.highlightElement(block);
        });
    }

    // Interactive blog tables: row/column read animation in vanilla JS.
    initVizTables();

    // Skills card cursor spotlight
    initSkillsSpotlight();

    // Home page hero / stat / tilt-card interactions
    initHomeEffects();
    initCarousels();

    // Hero name: type it out once on the home page (clear first: Blazor
    // enhanced navigation can rebuild the node and re-fire init).
    initHeroTyping();


    // TOC scroll spy (always visible on mobile; no visibility gate needed)
    if (document.getElementById('toc-desktop') || document.getElementById('toc-mobile')) {
        initTocScrollSpy();
    }
}

// Interactive blog tables: replay row/column reads without a circuit.
function initVizTables() {
    document.querySelectorAll('[data-viz-table]').forEach(function (wrap) {
        if (wrap.dataset.vizReady) return;
        wrap.dataset.vizReady = '1';

        var rows = Array.prototype.slice.call(wrap.querySelectorAll('tbody tr'));
        var cells = Array.prototype.slice.call(wrap.querySelectorAll('.viz-cell'));
        var fill = wrap.querySelector('.viz-progress-fill');
        var counter = wrap.querySelector('.viz-read-counter');
        var buttons = Array.prototype.slice.call(wrap.querySelectorAll('[data-viz-mode]'));
        var selected = (wrap.getAttribute('data-selected') || '').split('|').filter(Boolean);
        var total = cells.length;
        var timer = null;

        function stop() { if (timer) { clearInterval(timer); timer = null; } }
        function reset() {
            stop();
            cells.forEach(function (c) { c.classList.remove('cell-read'); c.classList.add('cell-dim'); });
            rows.forEach(function (r) { r.classList.remove('active-row'); });
            if (fill) fill.style.width = '0%';
            if (counter) counter.textContent = 'disk read: 0 / ' + total + ' cells';
        }
        function setMode(mode) {
            buttons.forEach(function (b) {
                var on = b.getAttribute('data-viz-mode') === mode;
                b.classList.toggle('active', on);
                b.setAttribute('aria-pressed', on ? 'true' : 'false');
            });
        }
        function play(mode) {
            reset();
            setMode(mode);
            var steps = [];
            if (mode === 'row') {
                rows.forEach(function (row) {
                    steps.push(Array.prototype.slice.call(row.querySelectorAll('.viz-cell')));
                });
            } else {
                cells.forEach(function (cell) {
                    if (selected.indexOf(cell.getAttribute('data-col')) >= 0) steps.push([cell]);
                });
            }
            if (!steps.length) return;
            var i = 0;
            timer = setInterval(function () {
                steps[i].forEach(function (c) { c.classList.remove('cell-dim'); c.classList.add('cell-read'); });
                i++;
                if (fill) fill.style.width = Math.min(100, i / steps.length * 100) + '%';
                if (counter) counter.textContent = 'disk read: ' + Math.round(i / steps.length * total) + ' / ' + total + ' cells';
                if (i >= steps.length) {
                    stop();
                    if (fill) fill.style.width = '100%';
                    if (counter) counter.textContent = 'disk read: ' + total + ' / ' + total + ' cells';
                }
            }, 140);
        }

        buttons.forEach(function (b) {
            b.addEventListener('click', function () { play(b.getAttribute('data-viz-mode')); });
        });
    });
}

// Skills card: track mouse position and expose it as CSS vars for the spotlight.
var __skillsSpotlightBound;

function initSkillsSpotlight() {
    var cards = document.querySelectorAll('.skills-card');
    if (cards.length === 0) return;

    if (__skillsSpotlightBound) {
        document.removeEventListener('mousemove', __skillsSpotlightBound);
        __skillsSpotlightBound = null;
    }

    __skillsSpotlightBound = function (e) {
        cards.forEach(function (card) {
            var r = card.getBoundingClientRect();
            if (e.clientX < r.left || e.clientX > r.right ||
                e.clientY < r.top  || e.clientY > r.bottom) {
                return;
            }
            var x = ((e.clientX - r.left) / r.width)  * 100;
            var y = ((e.clientY - r.top)  / r.height) * 100;
            card.style.setProperty('--mx', x.toFixed(1) + '%');
            card.style.setProperty('--my', y.toFixed(1) + '%');
        });
    };
    document.addEventListener('mousemove', __skillsSpotlightBound, { passive: true });
}

var __homeStatsTimer;

async function refreshHomeStats() {
    try {
        var res = await fetch('/api/public/stats', { cache: 'no-store' });
        if (!res.ok) return;
        var s = await res.json();
        setStat('#home-stat-visits', s.totalVisits);
        setStat('#home-stat-messages', s.messagesTotal);
        setStat('#home-stat-projects', s.projectsCount);
        var uptimeEl = document.querySelector('#home-stat-uptime');
        if (uptimeEl) {
            var text = faNum(s.uptimePercent.toFixed(1)) + '\u066C';
            if (uptimeEl.textContent !== text) {
                uptimeEl.textContent = text;
                uptimeEl.animate([{ opacity: .25 }, { opacity: 1 }], { duration: 400 });
            }
        }
    } catch (err) { /* ignore */ }
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initPageScripts);
} else {
    initPageScripts();
}

// TOC scroll spy (desktop sidebar + mobile "section rail") --------------------
var __tocScrollCleanup;

function initTocScrollSpy() {
    if (__tocScrollCleanup) __tocScrollCleanup();

    var tocDesktop = document.getElementById('toc-desktop');
    var tocMobile = document.getElementById('toc-mobile'); // section rail

    // Collect all heading targets from desktop TOC links
    var desktopLinks = tocDesktop ? tocDesktop.querySelectorAll('a[data-target]') : [];
    var mobileLinks = tocMobile ? tocMobile.querySelectorAll('a[data-toc-link]') : [];
    if (desktopLinks.length === 0 && mobileLinks.length === 0) return;

    // Build list of heading elements and link map
    var headings = [];
    var linkMap = {};
    desktopLinks.forEach(function (link) {
        var id = link.getAttribute('data-target');
        var el = document.getElementById(id);
        if (el) {
            headings.push(el);
            linkMap[id] = { desktop: link, mobile: null };
        }
    });
    mobileLinks.forEach(function (link) {
        var id = link.getAttribute('data-toc-id') || (link.getAttribute('href') || '').replace(/^#/, '');
        if (id) {
            if (linkMap[id]) {
                linkMap[id].mobile = link;
            } else {
                var el = document.getElementById(id);
                if (el) {
                    headings.push(el);
                    linkMap[id] = { desktop: null, mobile: link };
                }
            }
        }
    });

    // Top-level (h2) count for the "X of Y" counter pill
    var topLevelIds = [];
    if (tocMobile) {
        var seen = {};
        tocMobile.querySelectorAll('.toc-rail-pill[data-toc-level="2"]').forEach(function (pill) {
            var id = pill.getAttribute('data-toc-id');
            if (id && !seen[id]) { seen[id] = true; topLevelIds.push(id); }
        });
        if (topLevelIds.length === 0) {
            // Fallback: use first link per group
            mobileLinks.forEach(function (l) { topLevelIds.push(l.getAttribute('data-toc-id')); });
        }
    }
    var topLevelIndex = {};
    topLevelIds.forEach(function (id, i) { topLevelIndex[id] = i + 1; });

    // Mobile section-rail references
    var railTrack = document.getElementById('toc-mobile-track');
    var railPills = railTrack ? railTrack.querySelectorAll('.toc-rail-pill') : [];
    var railCounterEl = document.getElementById('toc-mobile-counter-current');
    var sheetCounterEl = document.getElementById('toc-mobile-sheet-counter-current');
    var mobileProgressEl = document.getElementById('toc-mobile-progress-bar');

    // Auto-assign the visible numeric badge (1..N) on each h2 pill
    var n2 = 0;
    railPills.forEach(function (p) {
        if (p.getAttribute('data-toc-level') === '2') {
            n2 += 1;
            var badge = p.querySelector('.toc-rail-num');
            if (badge) badge.textContent = faNum(String(n2));
        }
    });

    // Active numeric badge updater
    function setActivePill(activeId) {
        // Re-resolve live (Blazor may have replaced prerendered nodes).
        var liveRail = document.getElementById('toc-mobile');
        if (!liveRail) return;
        var liveTrack = document.getElementById('toc-mobile-track');
        var livePills = liveRail.querySelectorAll('.toc-rail-pill');
        var currentPill = null;
        livePills.forEach(function (p) {
            var id = p.getAttribute('data-toc-id');
            var match = id === activeId;
            p.classList.toggle('active', match);
            p.setAttribute('aria-selected', match ? 'true' : 'false');
            if (match) currentPill = p;
        });
        // Scroll the active pill into view inside the horizontal track
        if (currentPill && liveTrack) {
            try {
                var trackRect = liveTrack.getBoundingClientRect();
                var pillRect = currentPill.getBoundingClientRect();
                var delta = (pillRect.left + pillRect.width / 2) - (trackRect.left + trackRect.width / 2);
                if (Math.abs(delta) > 4) {
                    liveTrack.scrollBy({ left: delta, behavior: (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) ? 'auto' : 'smooth' });
                }
            } catch (e) { /* ignore */ }
        }
    }

    function updateCounter(activeId) {
        if (!activeId) {
            if (railCounterEl) railCounterEl.textContent = faNum('0');
            if (sheetCounterEl) sheetCounterEl.textContent = faNum('0');
            if (mobileProgressEl) mobileProgressEl.style.width = '0%';
            return;
        }
        // For h3 ids, find the preceding h2
        var topId = activeId;
        if (topLevelIndex[activeId] == null) {
            for (var j = 0; j < headings.length; j++) {
                if (headings[j].id === activeId) {
                    for (var k = j; k >= 0; k--) {
                        if (topLevelIndex[headings[k].id] != null) { topId = headings[k].id; break; }
                    }
                    break;
                }
            }
        }
        var idx = topLevelIndex[topId] || 0;
        var numStr = faNum(String(idx));
        if (railCounterEl && railCounterEl.textContent !== numStr) {
            railCounterEl.textContent = numStr;
        }
        if (sheetCounterEl && sheetCounterEl.textContent !== numStr) {
            sheetCounterEl.textContent = numStr;
        }
        if (mobileProgressEl) {
            var total = topLevelIds.length || 1;
            var pct = Math.min(100, Math.max(0, (idx / total) * 100));
            mobileProgressEl.style.width = pct + '%';
        }
    }

    // Scroll spy: find which heading is currently in view.
    // A heading is "active" once its top has crossed a threshold near the top
    // of the viewport (must match the CSS scroll-margin-top on h2/h3).
    var activeId = null;
    // Threshold must sit BELOW the sticky header + scroll-margin (100px): a
    // heading scrolled to its margin counts as current, so after a TOC click
    // the clicked heading (not the previous one) is highlighted.
    var VIEW_THRESHOLD = 160; // px from top of viewport
    function updateActive() {
        var scrollY = window.scrollY || window.pageYOffset;
        var current = null;
        // Re-resolve live (Blazor interactive re-render replaces nodes).
        var liveDesktop = document.getElementById('toc-desktop');
        var liveMobile = document.getElementById('toc-mobile');
        var liveHeadings = [];
        var seenH = {};
        document.querySelectorAll('.markdown-body h2, .markdown-body h3').forEach(function (h) {
            if (h.id && !seenH[h.id]) { seenH[h.id] = true; liveHeadings.push(h); }
        });
        if (liveHeadings.length === 0) liveHeadings = headings;
        headings = liveHeadings;
        for (var i = 0; i < headings.length; i++) {
            var rect = headings[i].getBoundingClientRect();
            // Heading is "past" the threshold once rect.top <= VIEW_THRESHOLD.
            // Using rect.top directly (viewport-relative) avoids the
            // scroll-margin-top math mistake that left the previous heading
            // highlighted after clicking a TOC link.
            if (rect.top <= VIEW_THRESHOLD) {
                current = headings[i].id;
            }
        }

        // If we haven't scrolled past the first heading yet, default to first
        if (!current && headings.length > 0) {
            current = headings[0].id;
        }

        // If scrolled all the way to the bottom, lock onto the last heading
        if (headings.length > 0) {
            var nearBottom = (window.innerHeight + scrollY) >= (document.documentElement.scrollHeight - 2);
            if (nearBottom) current = headings[headings.length - 1].id;
        }

        if (current !== activeId) {
            activeId = current;
            // Update desktop sidebar links (live query: nodes may be replaced)
            document.querySelectorAll('#toc-desktop a[data-target]').forEach(function (link) {
                link.classList.toggle('active', link.getAttribute('data-target') === current);
            });
            // Update mobile rail pills + sheet links (live query)
            document.querySelectorAll('#toc-mobile a[data-toc-id]').forEach(function (link) {
                link.classList.toggle('active', link.getAttribute('data-toc-id') === current);
            });
            setActivePill(current);
            updateCounter(current);
        }
    }

    function onScroll() {
        requestAnimationFrame(updateActive);
    }

    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    __tocScrollCleanup = function () {
        window.removeEventListener('scroll', onScroll);
    };
}

// Mobile section rail: expand/collapse "show all sections" sheet ---------------
function closeRailSheet(rail) {
    if (!rail) return;
    rail.classList.remove('expanded');
    var sheet = document.getElementById('toc-mobile-sheet');
    if (sheet) { sheet.setAttribute('hidden', ''); sheet.style.display = 'none'; }
    var btn = document.getElementById('toc-mobile-toggle');
    if (btn) btn.setAttribute('aria-expanded', 'false');
    var bd = document.querySelector('.toc-rail-backdrop');
    if (bd) { bd.classList.remove('visible'); setTimeout(function () { if (bd.parentNode) bd.parentNode.removeChild(bd); }, 250); }
}

function openRailSheet(rail) {
    if (!rail) return;
    rail.classList.add('expanded');
    var sheet = document.getElementById('toc-mobile-sheet');
    if (sheet) { sheet.removeAttribute('hidden'); sheet.style.display = ''; }
    var btn = document.getElementById('toc-mobile-toggle');
    if (btn) btn.setAttribute('aria-expanded', 'true');
    // Backdrop
    var bd = document.querySelector('.toc-rail-backdrop');
    if (!bd) {
        bd = document.createElement('div');
        bd.className = 'toc-rail-backdrop';
        document.body.appendChild(bd);
        bd.addEventListener('click', function () { closeRailSheet(rail); });
    }
    requestAnimationFrame(function () { bd.classList.add('visible'); });
}

document.addEventListener('click', function (e) {
    var rail = document.getElementById('toc-mobile');
    if (!rail) return;
    var target = e.target;

    var toggleBtn = target.closest && target.closest('#toc-mobile-toggle');
    if (toggleBtn) {
        e.preventDefault();
        if (rail.classList.contains('expanded')) closeRailSheet(rail);
        else openRailSheet(rail);
        return;
    }

    // Click on any link inside the sheet -> close the sheet
    var sheetList = document.getElementById('toc-mobile-list');
    if (sheetList && sheetList.contains(target)) {
        closeRailSheet(rail);
        return;
    }

    // Click on a pill in the rail track -> close sheet
    var track = document.getElementById('toc-mobile-track');
    if (track && track.contains(target)) {
        closeRailSheet(rail);
        return;
    }

    // Click outside the rail while expanded -> close
    if (rail.classList.contains('expanded') && !rail.contains(target)) {
        closeRailSheet(rail);
    }
});

// Close expanded sheet on Escape
document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    var rail = document.getElementById('toc-mobile');
    if (!rail || !rail.classList.contains('expanded')) return;
    closeRailSheet(rail);
    var btn = document.getElementById('toc-mobile-toggle');
    if (btn) btn.focus();
});

// Home page effects: stat-box spotlight + tilt-card / project-card / post-card 3D mouse tracking
var __homeMousemove;

function initHomeEffects() {
    if (__homeMousemove) {
        document.removeEventListener('mousemove', __homeMousemove);
        __homeMousemove = null;
    }

    var stats = document.querySelectorAll('.stat-box');
    // Same tilt + spotlight treatment as the home hero cards, applied to list cards too.
    var tilts = document.querySelectorAll('.tilt-card, .project-card, .post-card-search');

    if (stats.length === 0 && tilts.length === 0) return;

    var reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (reduced) return;

    __homeMousemove = function (e) {
        // Stat-box cursor spotlight
        stats.forEach(function (box) {
            var r = box.getBoundingClientRect();
            if (e.clientX < r.left || e.clientX > r.right ||
                e.clientY < r.top  || e.clientY > r.bottom) return;
            var x = ((e.clientX - r.left) / r.width)  * 100;
            var y = ((e.clientY - r.top)  / r.height) * 100;
            box.style.setProperty('--mx', x.toFixed(1) + '%');
            box.style.setProperty('--my', y.toFixed(1) + '%');
        });

        // Tilt-card 3D rotation + spotlight (works for home, project, and post list cards)
        tilts.forEach(function (card) {
            var r = card.getBoundingClientRect();
            if (e.clientX < r.left || e.clientX > r.right ||
                e.clientY < r.top  || e.clientY > r.bottom) return;
            var px = (e.clientX - r.left) / r.width;
            var py = (e.clientY - r.top)  / r.height;
            // Smaller tilt for list cards so the grid stays readable
            var isCompact = card.classList.contains('project-card') || card.classList.contains('post-card-search');
            var factor = isCompact ? 0.35 : 1;
            var ry = (px - 0.5) * 6 * factor;
            var rx = -(py - 0.5) * 5 * factor;
            card.style.setProperty('--ry', ry.toFixed(2) + 'deg');
            card.style.setProperty('--rx', rx.toFixed(2) + 'deg');
            card.style.setProperty('--mx', (px * 100).toFixed(1) + '%');
            card.style.setProperty('--my', (py * 100).toFixed(1) + '%');
        });
    };
    document.addEventListener('mousemove', __homeMousemove, { passive: true });

    // Smoothly reset tilt when the cursor leaves a card
    tilts.forEach(function (card) {
        card.addEventListener('mouseleave', function () {
            card.style.setProperty('--rx', '0deg');
            card.style.setProperty('--ry', '0deg');
        });
    });
}

// Hero name typing: types OwnerName once (~90ms/char) with a blinking caret.
// Skips when the user prefers reduced motion; clears any old timer on re-init.
var __heroTypeTimer = null;
function initHeroTyping() {
    var el = document.getElementById('hero-name');
    if (!el) return;
    var reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var full = el.getAttribute('data-text') || el.textContent || '';
    // Letter-by-letter typing: reveals the name one character at a time.
    // Clear any old timer first.
    if (__heroTypeTimer) { clearTimeout(__heroTypeTimer); __heroTypeTimer = null; }
    if (!full) return;
    if (reduced) {
        el.textContent = full;
        document.querySelectorAll('.hero-caret').forEach(function (c) { c.style.display = 'none'; });
        return;
    }
    var caret = el.parentNode ? el.parentNode.querySelector('.hero-caret') : null;
    if (caret) { caret.style.display = ''; caret.classList.remove('done'); }
    el.textContent = '';
    var ci = 0;
    (function next() {
        if (ci >= full.length) {
            if (caret) caret.classList.add('done');
            return;
        }
        ci++;
        el.textContent = full.slice(0, ci);
        __heroTypeTimer = setTimeout(next, 90);
    })();
}

// Carousels: keep prev/next disabled state in sync with scroll position
// (works in RTL too: scrollLeft sign differs, so compare absolutes).
function initCarousels() {
    document.querySelectorAll('.carousel').forEach(function (carousel) {
        var track = carousel.querySelector('.carousel-track');
        var prev = carousel.querySelector('.carousel-prev');
        var next = carousel.querySelector('.carousel-next');
        if (!track || !prev || !next) return;
        if (track.dataset.carouselBound === '1') return;
        track.dataset.carouselBound = '1';
        function update() {
            var maxScroll = track.scrollWidth - track.clientWidth;
            var pos = Math.abs(track.scrollLeft);
            prev.disabled = maxScroll <= 4 || pos <= 4;
            next.disabled = maxScroll <= 4 || pos >= maxScroll - 4;
        }
        track.addEventListener('scroll', update, { passive: true });
        window.addEventListener('resize', update);
        requestAnimationFrame(update);
    });
}

// Admin post editor helpers -------------------------------------------------------
function getFieldValues() {
    return {
        title: (document.getElementById('title') || {}).value || '',
        content: (document.getElementById('content') || {}).value || '',
        tags: (document.getElementById('tags') || {}).value || '',
        category: (document.getElementById('category') || {}).value || '',
        featured: (document.getElementById('featured') || {}).checked || false
    };
}
window.getFieldValues = getFieldValues;

// blazor.web.js defines window.Blazor after this file — hook enhanced nav at window load.
function switchTab(btn) {
    var wrap = btn.closest('.tabs');
    if (!wrap) return;
    var nav = wrap.querySelector('.tabs-nav');
    var panes = wrap.querySelectorAll('.tab-pane');
    var btns = wrap.querySelectorAll('.tab-btn');
    var idx = Array.from(btns).indexOf(btn);
    btns.forEach(function (b) { b.classList.remove('active'); });
    panes.forEach(function (p) { p.classList.remove('active'); });
    btn.classList.add('active');
    if (panes[idx]) panes[idx].classList.add('active');
}

window.addEventListener('load', function () {
    if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
        try { window.Blazor.addEventListener('enhancedload', initPageScripts); } catch (err) { /* older runtime */ }
    }
});

// Blog search: handled in Blazor (@oninput, in place). The old JS auto-submit
// reloaded the page after each key press and stole focus from the input.
function initBlogSearch() { /* no-op: search is Blazor-driven now */ }

// Mobile section rail expand/collapse + click-outside auto-close handled in
// the dedicated block above (openRailSheet / closeRailSheet).

// Carousel navigation
document.addEventListener('click', function (e) {
    var btn = e.target.closest ? e.target.closest('.carousel-btn') : null;
    if (!btn) return;

    var carousel = btn.closest('.carousel');
    if (!carousel) return;

    var track = carousel.querySelector('.carousel-track');
    if (!track) return;

    var card = track.querySelector('.carousel-card');
    if (!card) return;

    var cardStyle = getComputedStyle(card);
    var cardWidth = card.offsetWidth + parseInt(cardStyle.marginLeft || '0') + parseInt(cardStyle.marginRight || '0');
    var scrollAmount = cardWidth * 2; // scroll 2 cards at a time
    var scrollBeh = (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) ? 'auto' : 'smooth';

    if (btn.classList.contains('carousel-prev')) {
        track.scrollBy({ left: -scrollAmount, behavior: scrollBeh });
    } else if (btn.classList.contains('carousel-next')) {
        track.scrollBy({ left: scrollAmount, behavior: scrollBeh });
    }
});
var __profileImageHandler;
function addProfileImageListener(dotNetRef) {
    removeProfileImageListener();
    __profileImageHandler = function (e) {
        dotNetRef.invokeMethodAsync('OnProfileImageUploaded', e.detail.url);
    };
    window.addEventListener('profile-image-uploaded', __profileImageHandler);
}
function removeProfileImageListener() {
    if (__profileImageHandler) {
        window.removeEventListener('profile-image-uploaded', __profileImageHandler);
        __profileImageHandler = null;
    }
}

// Command palette (Ctrl/⌘+K) + dialogs ---------------------------------------
// Filtering and keyboard selection run here so the public palette needs no
// Blazor circuit. Items are rendered once by CommandPalette.razor.
(function(){
  var lastFocus=null;
  function dlg(){return document.getElementById('cmdk');}
  function input(){return document.getElementById('cmdk-q');}
  function norm(s){
    return (s||'').toLowerCase()
      .replace(/ي/g,'ی').replace(/ك/g,'ک')
      .replace(/\u200c/g,' ').replace(/\u200d/g,'')
      .replace(/[۰-۹]/g,function(d){return String(d.charCodeAt(0)-0x06F0);})
      .replace(/[٠-٩]/g,function(d){return String(d.charCodeAt(0)-0x0660);})
      .replace(/\s+/g,' ').trim();
  }
  var visible=[], sel=0;
  function render(){
    var d=dlg(); if(!d) return;
    var q=norm(input() ? input().value : '');
    var all=Array.prototype.slice.call(d.querySelectorAll('[data-cmdk-item]'));
    visible=[];
    all.forEach(function(it){
      var match=!q || (it.getAttribute('data-search')||'').indexOf(q)>=0;
      it.hidden=!match || visible.length>= (q?10:8);
      if(!it.hidden) visible.push(it);
      it.setAttribute('aria-selected','false');
      it.classList.remove('sel');
    });
    sel=0;
    if(visible[sel]){visible[sel].classList.add('sel');visible[sel].setAttribute('aria-selected','true');}
    var empty=document.getElementById('cmdk-empty'); if(empty) empty.hidden=visible.length>0;
  }
  function move(delta){
    if(!visible.length) return;
    if(visible[sel]){visible[sel].classList.remove('sel');visible[sel].setAttribute('aria-selected','false');}
    sel=(sel+delta+visible.length)%visible.length;
    visible[sel].classList.add('sel');visible[sel].setAttribute('aria-selected','true');
    visible[sel].scrollIntoView({block:'nearest'});
  }
  function go(it){
    if(!it) return;
    if(it.getAttribute('data-theme')){ toggleTheme(); window.closeCmdk(); return; }
    var url=it.getAttribute('data-url');
    if(url) location.href=url;
  }
  window.openCmdk=function(){
    var d=dlg(); if(!d) return;
    lastFocus=document.activeElement;
    if(!d.open) d.showModal();
    var q=input(); if(q){q.focus(); q.select && q.select();}
    render();
  };
  window.closeCmdk=function(){var d=dlg(); if(d&&d.open) d.close();};
  document.addEventListener('click',function(e){
    if(e.target.closest && e.target.closest('[data-cmdk-open]')) window.openCmdk();
    var d=dlg(); if(d&&d.open&&e.target===d) window.closeCmdk();
    var clear=e.target.closest && e.target.closest('[data-cmdk-clear]');
    if(clear){var q=input(); if(q){q.value=''; q.focus();} render(); return;}
    var item=e.target.closest && e.target.closest('[data-cmdk-item]');
    if(item) go(item);
  });
  document.addEventListener('input',function(e){
    if(e.target && e.target.id==='cmdk-q') render();
  });
  document.addEventListener('keydown',function(e){
    if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault(); window.openCmdk();}
    if(e.key==='/'&&!/INPUT|TEXTAREA|SELECT/.test(document.activeElement?.tagName||'')){
      var s=document.getElementById('blog-search-input'); if(s){e.preventDefault(); s.focus();}
    }
    if(e.target && e.target.id==='cmdk-q'){
      if(e.key==='ArrowDown'){e.preventDefault(); move(1);}
      else if(e.key==='ArrowUp'){e.preventDefault(); move(-1);}
      else if(e.key==='Enter'){e.preventDefault(); go(visible[sel]);}
    }
  });
  document.addEventListener('close',function(e){
    if(e.target&&e.target.id==='cmdk'&&lastFocus&&lastFocus.focus) lastFocus.focus();
  },true);
})();

// Reading progress (works for .prog inside main) ------------------------------
function initReadingProgress2(){
  var el=document.getElementById('reading-progress'); if(!el) return;
  function upd(){
    var h=document.documentElement;
    var max=h.scrollHeight-h.clientHeight;
    var pct=max>0? (h.scrollTop/max*100):0;
    el.style.width=pct+'%';
  }
  window.removeEventListener('scroll',upd);
  window.addEventListener('scroll',upd,{passive:true}); upd();
}
var _origInitPageScripts = typeof initPageScripts==='function' ? initPageScripts : null;
if(_origInitPageScripts){ /* also run our progress init on navigations via observer below */ }
document.addEventListener('Blazor enhanced navigation state update',function(){ setTimeout(initReadingProgress2,50); });
window.addEventListener('load',function(){ setTimeout(initReadingProgress2,50); });

// Trace panel: fill once, survive Blazor re-renders -----------------------------
(function(){
  var cache={}, loading={};
  function kindColor(k){return k==='data'?'var(--trace-db)':k==='ui'?'var(--trace-render)':k==='ok'?'var(--ok)':'var(--trace-request)';}
  function kindTextColor(k){
    var c=kindColor(k);
    // The bar uses the raw kind color. The text needs a darker, readable
    // version of the same hue (amber #FFBA00 is too light for text).
    if(k==='data') return 'color-mix(in srgb,var(--trace-db) 80%,var(--primary))';
    if(k==='ui') return 'color-mix(in srgb,var(--trace-render) 85%,var(--primary))';
    return 'color-mix(in srgb,'+c+' 100%,var(--primary))';
  }
  function render(panel,rows,d){
    var total=Math.max(1,d.totalMs);
    var el=document.getElementById('trace-total');
    if(el) el.textContent=Math.round(d.totalMs)+' ms';
    rows.innerHTML='';
    d.spans.forEach(function(s){
      var b=document.createElement('button');
      b.type='button'; b.className='span trace-row'; b.setAttribute('aria-pressed','false');
      var x=(s.startMs/total*100), w=Math.max(1.5,s.durationMs/total*100);
      b.style.setProperty('--c', kindColor(s.kind));
      b.innerHTML='<span class="trace-name"></span><span class="tr"><i style="--c:'+kindColor(s.kind)+';--x:'+x+'%;--w:'+w+'%"></i></span><span class="trace-dur"></span>';
      b.children[0].textContent=s.name; b.children[2].textContent=Math.round(s.durationMs)+'ms';
      b.children[0].style.color=kindTextColor(s.kind);
      b.children[2].style.color=kindTextColor(s.kind);
      b.addEventListener('click',function(){
        document.querySelectorAll('.trace-row').forEach(function(r){r.setAttribute('aria-pressed','false');});
        b.setAttribute('aria-pressed','true');
        var ex=document.getElementById('trace-explain'); if(ex){ ex.textContent=s.explanation||''; ex.style.color=kindTextColor(s.kind); ex.style.background='color-mix(in srgb,'+kindColor(s.kind)+' 16%,transparent)'; ex.style.borderTopColor='color-mix(in srgb,'+kindColor(s.kind)+' 55%,transparent)'; }
      });
      rows.appendChild(b);
    });
    panel.hidden=false;
  }
  function fill(){
    var panel=document.getElementById('trace-panel'); if(!panel) return;
    var rows=document.getElementById('trace-rows'); if(!rows) return;
    var id=panel.getAttribute('data-trace-id'); if(!id) return;
    if(cache[id]){ if(!rows.children.length) render(panel,rows,cache[id]); else panel.hidden=false; return; }
    if(loading[id]) return;
    loading[id]=true;
    fetch('/api/trace/'+encodeURIComponent(id),{cache:'no-store'})
      .then(function(r){return r.ok?r.json():null;})
      .then(function(d){
        if(!d||!d.spans||!d.spans.length){ loading[id]=false; return; }
        cache[id]=d;
        render(panel,rows,d);
      })
      .catch(function(){ loading[id]=false; });
  }
  var tries=0;
  function tick(){ fill(); if(++tries<60) setTimeout(tick,500); }
  if(document.readyState==='loading') document.addEventListener('DOMContentLoaded',tick);
  else tick();
})();

// Firefox needs dataTransfer data before it starts a native HTML5 drag.
document.addEventListener('dragstart',function(e){
  if(!e.dataTransfer) return;
  try{ e.dataTransfer.setData('text/plain',''); e.dataTransfer.effectAllowed='move'; }catch(_){ }
});

// Creative board drawing canvas (admin) ----------------------------------------
// Pointer-based drawing on the board editor canvases. boardCanvasToDataUrl
// returns the PNG data URL the admin page saves as the card image.
function __boardCanvasCtx(id) {
    var c = document.getElementById(id);
    if (!c || !c.getContext) return null;
    if (!c.dataset.boardBound) {
        c.dataset.boardBound = '1';
        c.width = 800; c.height = 450;
        var ctx = c.getContext('2d');
        ctx.lineCap = 'round'; ctx.lineJoin = 'round';
        var drawing = false, last = null;
        function pos(e) {
            var r = c.getBoundingClientRect();
            return { x: (e.clientX - r.left) * (c.width / r.width), y: (e.clientY - r.top) * (c.height / r.height) };
        }
        c.addEventListener('pointerdown', function (e) { drawing = true; last = pos(e); c.setPointerCapture(e.pointerId); });
        c.addEventListener('pointermove', function (e) {
            if (!drawing) return;
            var p = pos(e);
            ctx.strokeStyle = __boardDrawColor(c) || '#0C3B2E';
            ctx.lineWidth = 4;
            ctx.beginPath(); ctx.moveTo(last.x, last.y); ctx.lineTo(p.x, p.y); ctx.stroke();
            last = p;
        });
        function stop() { drawing = false; last = null; }
        c.addEventListener('pointerup', stop);
        c.addEventListener('pointercancel', stop);
    }
    return c.getContext('2d');
}
function __boardDrawColor(canvas) {
    var wrap = canvas.closest('.card');
    var inp = wrap && wrap.querySelector('.draw-color');
    return inp ? inp.value : '#0C3B2E';
}
window.boardCanvasClear = function (id) {
    var ctx = __boardCanvasCtx(id);
    var c = document.getElementById(id);
    if (ctx && c) ctx.clearRect(0, 0, c.width, c.height);
};
window.boardCanvasToDataUrl = function (id) {
    __boardCanvasCtx(id);
    var c = document.getElementById(id);
    return c ? c.toDataURL('image/png') : '';
};
// Bind every board canvas already on the page (after Blazor renders them).
document.addEventListener('pointerdown', function (e) {
    if (e.target && e.target.classList && e.target.classList.contains('board-canvas')) __boardCanvasCtx(e.target.id);
}, true);
