// Generates Components/Shared/IsoHero.razor: an isometric line drawing of a
// developer workstation (monitor, keyboard, server tower, database) built with
// the isometric-technical-drawing kernel. Every point comes from iso(x, y, z).
//
// Usage: node scripts/generate-iso-hero.mjs
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import { createIso, depthSort, fit } from '../.agents/skills/isometric-technical-drawing/scripts/isometric.js';

const here = dirname(fileURLToPath(import.meta.url));
const out = join(here, '..', 'Components', 'Shared', 'IsoHero.razor');

// ---- World geometry -------------------------------------------------------
const monitor = { x: 20, y: 20, z: 18, w: 110, d: 10, h: 66 };
const stand = { x: 62, y: 12, z: 4, w: 26, d: 18, h: 14 };
const foot = { x: 48, y: 4, z: 0, w: 54, d: 32, h: 4 };
const keyboard = { x: 25, y: 48, z: 0, w: 100, d: 24, h: 4 };
const tower = { x: 150, y: 20, z: 0, w: 62, d: 78, h: 56 };
const disks = [0, 1, 2].map((k) => ({ x: 190, y: 120, z: k * 12, radius: 20, h: 9 }));
const diskFoot = ({ x, y, z, radius, h }) => ({ x: x - radius, y: y - radius, z, w: 2 * radius, d: 2 * radius, h });

const solids = [monitor, stand, foot, keyboard, tower, ...disks];
const frame = fit([monitor, stand, foot, keyboard, tower, ...disks.map(diskFoot)], { width: 560, pad: 18 });
const k = createIso({ scale: frame.scale, origin: frame.origin });
const width = frame.width;
const height = frame.height;

// ---- Face helpers ---------------------------------------------------------
const onLeft = (box, x0, x1, z0, z1) =>
  k.face([
    [x0, box.y + box.d, z1],
    [x1, box.y + box.d, z1],
    [x1, box.y + box.d, z0],
    [x0, box.y + box.d, z0],
  ]);
const onRight = (box, y0, y1, z0, z1) =>
  k.face([
    [box.x + box.w, y0, z1],
    [box.x + box.w, y1, z1],
    [box.x + box.w, y1, z0],
    [box.x + box.w, y0, z0],
  ]);

// ---- Detail per solid -----------------------------------------------------
// Monitor screen (left face, facing +y): code lines + one accent status bar.
const screenY = monitor.y + monitor.d;
const codeLines = Array.from({ length: 7 }, (_, n) => {
  const z = 70 - n * 6;
  const x1 = 44 + ((n * 37) % 58);
  return k.seg(k.iso(34, screenY, z), k.iso(x1, screenY, z));
}).join('');
const monitorDetail = `
    <path class="etch" d="${onLeft(monitor, 26, 124, 24, 78)}"/>
    <path class="etch" d="${codeLines}"/>
    <path class="light" d="${onLeft(monitor, 112, 120, 71, 76)}"/>`;

// Keyboard keys: a 10 x 3 grid of small quads on the top surface.
const keyZ = keyboard.z + keyboard.h;
const keyPaths = [];
for (let r = 0; r < 3; r++) {
  for (let c = 0; c < 10; c++) {
    keyPaths.push(k.quad(29 + c * 9.5, 51 + r * 7.5, 7, 5, keyZ));
  }
}
const keyboardDetail = `<path class="etch" d="${keyPaths.join('')}"/>`;

// Tower front (left face): two bays, vents and an accent status light.
const towerY = tower.y + tower.d;
const vents = Array.from({ length: 9 }, (_, n) => {
  const x = 158 + n * 5;
  return k.seg(k.iso(x, towerY, 42), k.iso(x, towerY, 51));
}).join('');
const towerFront = `
    <path class="etch" d="${onLeft(tower, 157, 205, 10, 20)}"/>
    <path class="etch" d="${onLeft(tower, 157, 205, 25, 35)}"/>
    <path class="etch" d="${vents}"/>
    <path class="light" d="${onLeft(tower, 196, 202, 46, 52)}"/>`;
// Tower side (right face): one inset panel.
const towerSide = `<path class="etch" d="${onRight(tower, 34, 76, 14, 42)}"/>`;
// Tower top: a fan ring with a hub.
const towerTop = `<path class="etch" d="${k.ring('z', [181, 59, tower.h], 16)}${k.ring('z', [181, 59, tower.h], 5)}"/>`;

// Database: one etch ring on each platter top.
const diskDetail = ({ x, y, z, h }) => `<path class="etch" d="${k.ring('z', [x, y, z + h], 12)}"/>`;

const detailFor = new Map([
  [monitor, monitorDetail],
  [keyboard, keyboardDetail],
  [tower, towerFront + towerSide + towerTop],
]);

// ---- Paint order ----------------------------------------------------------
const items = solids.map((box) => ({
  box,
  boxOf: box === undefined ? diskFoot : (b) => (b.radius ? diskFoot(b) : b),
}));
const ordered = depthSort(
  solids.map((s) => ({ s })),
  (item) => (item.s.radius ? diskFoot(item.s) : item.s),
);

const solid = ({ left, right, edges, top }, extra = '') => `
    <path class="left" d="${left}"/><path class="right" d="${right}"/>
    <path class="edges" d="${edges}"/><path class="top" d="${top}"/>${extra}`;

// Connectors on the ground, painted before the solids.
const cable = k.pathOf(
  [
    [125, 60],
    [150, 60],
  ].map(([x, y]) => k.iso(x, y, 0)),
  false,
);

const body = ordered
  .map(({ s }) => {
    const faces = s.radius ? k.cylinder(s) : k.slab(s);
    const detail = s.radius ? diskDetail(s) : detailFor.get(s) || '';
    return `${solid(faces, detail)}`;
  })
  .join('');

const svg = `<svg xmlns="http://www.w3.org/2000/svg" class="iso-hero" viewBox="0 0 ${width} ${height}" width="${width}" height="${height}" role="img" aria-label="نقشه ایزومتریک میز کار توسعه‌دهنده: نمایشگر، کیبورد، سرور و پایگاه داده">
  <path class="cable" d="${cable}"/>${body}
</svg>`;

const razor = `@* Generated by scripts/generate-iso-hero.mjs. Do not edit by hand; change the script and rerun it. *@
${svg}
`;

writeFileSync(out, razor, 'utf8');
console.log(`wrote ${out} (${width}x${height})`);
