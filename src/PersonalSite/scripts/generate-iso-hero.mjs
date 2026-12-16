// Generates Components/Shared/IsoHero.razor: an isometric line drawing of a
// developer workstation (monitor, keyboard, server tower, database) built with
// the isometric-technical-drawing kernel. Every point comes from iso(x, y, z).
// The animation hooks (code lines, lamps, fan ring, cable, keys) are styled in
// wwwroot/css/redesign.css.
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

// ---- Monitor: typed C# code on the screen ---------------------------------
// Each line draws itself left to right, one after the other, then holds and
// fades out as the loop restarts. Indentation and length vary like real code.
const screenY = monitor.y + monitor.d;
const codeRows = [
  [34, 66],
  [42, 94],
  [42, 112],
  [50, 86],
  [50, 118],
  [50, 74],
  [42, 96],
  [42, 108],
  [34, 60],
];
const codeLines = codeRows
  .map(([x0, x1], i) => {
    const z = 72 - i * 5;
    return `<path class="code-line" pathLength="1" style="animation-delay:${(0.15 + i * 0.32).toFixed(2)}s" d="${k.seg(k.iso(x0, screenY, z), k.iso(x1, screenY, z))}"/>`;
  })
  .join('\n    ');
// Blinking cursor block after the last line.
const cursor = `<path class="light cursor" d="${onLeft(monitor, 38, 41, 26, 31)}"/>`;
const monitorDetail = `
    <path class="etch" d="${onLeft(monitor, 26, 124, 24, 78)}"/>
    ${codeLines}
    ${cursor}
    <path class="light light-1" d="${onLeft(monitor, 112, 120, 71, 76)}"/>`;

// ---- Keyboard: 10 x 3 grid of keys, four of them press --------------------
const keyZ = keyboard.z + keyboard.h;
const pressKeys = new Set(['0,5', '1,1', '1,7', '2,3']);
const keyPaths = [];
const pressPaths = [];
for (let r = 0; r < 3; r++) {
  for (let c = 0; c < 10; c++) {
    const d = k.quad(29 + c * 9.5, 51 + r * 7.5, 7, 5, keyZ);
    if (pressKeys.has(`${r},${c}`)) pressPaths.push(d);
    else keyPaths.push(d);
  }
}
const keyboardDetail = `
    <path class="etch" d="${keyPaths.join('')}"/>
    ${pressPaths
      .map(
        (d, i) =>
          `<path class="key-press" style="animation-delay:${(0.4 + i * 0.7).toFixed(2)}s" d="${d}"/>`,
      )
      .join('\n    ')}`;

// ---- Tower: bays, vents, two flashing lamps, fan ring, side panel ---------
const towerY = tower.y + tower.d;
const vents = Array.from({ length: 9 }, (_, n) => {
  const x = 158 + n * 5;
  return k.seg(k.iso(x, towerY, 42), k.iso(x, towerY, 51));
}).join('');
const towerFront = `
    <path class="etch" d="${onLeft(tower, 157, 205, 10, 20)}"/>
    <path class="etch" d="${onLeft(tower, 157, 205, 25, 35)}"/>
    <path class="etch" d="${vents}"/>
    <path class="light light-1" d="${onLeft(tower, 194, 200, 46, 52)}"/>
    <path class="light light-2" d="${onLeft(tower, 183, 189, 46, 52)}"/>`;
// Side panel (right face) and a recessed handle slot.
const towerSide = `<path class="etch" d="${onRight(tower, 34, 76, 14, 42)}"/>`;
// Top fan: the outer ring spins as dashes around the hub.
const towerTop = `
    <path class="etch fan-spin" pathLength="1" d="${k.ring('z', [181, 59, tower.h], 16)}"/>
    <path class="etch" d="${k.ring('z', [181, 59, tower.h], 5)}"/>`;

// ---- Database: etch ring on each platter; the top one spins ---------------
const topDisk = disks[disks.length - 1];
const diskDetail = (d) =>
  d === topDisk
    ? `<path class="etch fan-spin" pathLength="1" d="${k.ring('z', [d.x, d.y, d.z + d.h], 12)}"/>`
    : `<path class="etch" d="${k.ring('z', [d.x, d.y, d.z + d.h], 12)}"/>`;

const detailFor = new Map([
  [monitor, monitorDetail],
  [keyboard, keyboardDetail],
  [tower, towerFront + towerSide + towerTop],
]);

// ---- Paint order ----------------------------------------------------------
const ordered = depthSort(
  solids.map((s) => ({ s })),
  (item) => (item.s.radius ? diskFoot(item.s) : item.s),
);

const solid = ({ left, right, edges, top }, extra = '') => `
    <path class="left" d="${left}"/><path class="right" d="${right}"/>
    <path class="edges" d="${edges}"/><path class="top" d="${top}"/>${extra}`;

const body = ordered
  .map(({ s }) => {
    const faces = s.radius ? k.cylinder(s) : k.slab(s);
    const detail = s.radius ? diskDetail(s) : detailFor.get(s) || '';
    return `${solid(faces, detail)}`;
  })
  .join('');

// Connector on the ground, painted before the solids, with a data pulse on top.
const cableD = k.pathOf(
  [
    [125, 60],
    [150, 60],
  ].map(([x, y]) => k.iso(x, y, 0)),
  false,
);

const svg = `<svg xmlns="http://www.w3.org/2000/svg" class="iso-hero" viewBox="0 0 ${width} ${height}" width="${width}" height="${height}" role="img" aria-label="نقشه ایزومتریک میز کار توسعه‌دهنده: نمایشگر، کیبورد، سرور و پایگاه داده">
  <path class="cable" d="${cableD}"/>
  <path class="cable-flow" pathLength="1" d="${cableD}"/>${body}
</svg>`;

const razor = `@* Generated by scripts/generate-iso-hero.mjs. Do not edit by hand; change the script and rerun it. *@
${svg}
`;

writeFileSync(out, razor, 'utf8');
console.log(`wrote ${out} (${width}x${height})`);
