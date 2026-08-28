#!/usr/bin/env python3
"""Run on production DB file: removes broken blog posts (empty/invalid Title, Slug, ContentHtml)."""
import sqlite3, sys, os
DB = sys.argv[1] if len(sys.argv) > 1 else "personal_site.db"
if not os.path.isfile(DB):
    print("DB not found:", DB)
    sys.exit(1)

conn = sqlite3.connect(DB)
c = conn.cursor()
# Find broken: empty/null title, slug, or content; or title is just whitespace/symbols
c.execute("SELECT Id, Title, Slug FROM BlogPosts")
rows = c.fetchall()
broken = []
for rid, title, slug in rows:
    bad = False
    if title is None or str(title).strip() == "" or len(str(title).strip()) < 2:
        bad = True
    if slug is None or str(slug).strip() == "" or len(str(slug).strip()) < 2:
        bad = True
    # Also check if ContentHtml is missing/empty
    c2 = conn.cursor()
    c2.execute("SELECT ContentHtml FROM BlogPosts WHERE Id=?", (rid,))
    html_row = c2.fetchone()
    if html_row is None or html_row[0] is None or str(html_row[0]).strip() == "":
        bad = True
    if bad:
        broken.append((rid, title, slug))

print("Broken posts found:", len(broken))
for rid, title, slug in broken:
    print("Deleting Id=", rid, "Title=", title, "Slug=", slug)
    c.execute("DELETE FROM BlogPosts WHERE Id=?", (rid,))

conn.commit()
print("Removed:", len(broken))
conn.close()
