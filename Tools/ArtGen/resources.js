'use strict';
// Resources (2026-12-03). Iterated as a preview (v1-v9) with Aleksa, now part of
// the set: the bottom of this file puts the new tiles into TILESET and the new
// icons into ICONS, so the normal ?save export writes them.
// previewResourcesV1() still renders the review sheets used during the design.
//
// Cinders (Cinder Mine) replaces Charwood (Gloomwood Grove);
// Heartbeets (Heartbeet Patch) replaces Bloodroot (Bloodroot Field);
// Souls (Styx) stays. Brightness is kept at the level of the current board.

const TINK = '#2E1712';   // terrain outline: warm dark, softer than INK

const RES_COLOR = { cinders: '#F07A2A', souls: '#3FB79F', heartbeets: '#A8264A' };

// =====================================================================
// CINDER MINE - warm stone slabs, glowing cracks, one ember pit. Mirrored only.
// =====================================================================
const CINDER = {
  base: '#4E2E26', light: '#5A352B', dark: '#432720',
  slab: '#6E4334', slabHi: '#8A5642', gap: '#24120E',
  glow: 'rgba(255,120,30,0.30)', lava: '#FF6B1A', core: '#FFD84A',
  coal: '#3A2F2D', coalHi: '#5B4C48', ember: '#FF7A24',
};

function cinderCrack(ctx, rng, a, b) {
  const pts = jagged(rng, a, b, 5, 40);
  taperedStroke(ctx, pts, 46, 22, CINDER.glow);
  taperedStroke(ctx, pts, 20, 9, CINDER.lava);
  taperedStroke(ctx, pts, 7, 3, CINDER.core);
}

function drawEmberChunk(ctx, rng, x, y, s) {
  const pts = blobPts(x, y, 34 * s, 28 * s, rng, { n: 6, wob: 0.22 });
  strokePts(ctx, pts, 13, TINK);
  fillPts(ctx, pts, CINDER.coal);
  ctx.save();
  smoothClosed(ctx, pts);
  ctx.clip();
  fillEllipse(ctx, x - 8 * s, y - 10 * s, 20 * s, 12 * s, CINDER.coalHi, -0.4);
  taperedStroke(ctx, [[x - 18 * s, y + 6 * s], [x, y - 2 * s], [x + 16 * s, y + 10 * s]], 8 * s, 5 * s, CINDER.ember);
  ctx.restore();
}

function drawPit(ctx, rng, x, y, s) {
  fillEllipse(ctx, x, y + 10 * s, 150 * s, 96 * s, 'rgba(0,0,0,0.25)');
  const rim = blobPts(x, y, 130 * s, 86 * s, rng, { n: 10, wob: 0.08 });
  strokePts(ctx, rim, 20, TINK);
  fillPts(ctx, rim, '#1A0F0E');
  // the glow at the bottom of the shaft
  fillEllipse(ctx, x, y + 26 * s, 92 * s, 44 * s, '#7A2A0E');
  fillEllipse(ctx, x, y + 32 * s, 66 * s, 30 * s, CINDER.lava);
  fillEllipse(ctx, x, y + 36 * s, 34 * s, 14 * s, CINDER.core);
  // rocks around the lip
  for (let i = 0; i < 9; i++) {
    const a = (i / 9) * Math.PI * 2 + rng.range(-0.15, 0.15);
    const rx = x + Math.cos(a) * 128 * s, ry = y + Math.sin(a) * 84 * s;
    const r = rng.range(24, 34) * s;
    const p = blobPts(rx, ry, r, r * 0.8, rng, { n: 6, wob: 0.18 });
    strokePts(ctx, p, 10, TINK);
    fillPts(ctx, p, i % 2 ? CINDER.slab : CINDER.slabHi);
  }
}

const WOOD = { plank: '#7A4B30', plankHi: '#9A6440', plankLo: '#5A3420', rail: '#9AA0A8', railLo: '#5E636B', metal: '#5B5E66', metalHi: '#80848C' };

function drawRails(ctx, pts) {
  // ties first, then the two steel rails
  const n = pts.length - 1;
  for (let i = 0; i < n; i++) {
    const a = pts[i], b = pts[i + 1];
    const ang = Math.atan2(b[1] - a[1], b[0] - a[0]), nx = -Math.sin(ang), ny = Math.cos(ang);
    const len = Math.hypot(b[0] - a[0], b[1] - a[1]);
    for (let d = 30; d < len; d += 92) {
      const x = a[0] + Math.cos(ang) * d, y = a[1] + Math.sin(ang) * d;
      ctx.beginPath();
      ctx.moveTo(x - nx * 62, y - ny * 62);
      ctx.lineTo(x + nx * 62, y + ny * 62);
      ctx.lineCap = 'round';
      ctx.lineWidth = 40;
      ctx.strokeStyle = TINK;
      ctx.stroke();
      ctx.lineWidth = 26;
      ctx.strokeStyle = WOOD.plankLo;
      ctx.stroke();
    }
  }
  for (const side of [-1, 1]) {
    const off = pts.map((p, i) => {
      const q = pts[Math.min(i + 1, n)], r = pts[Math.max(i - 1, 0)];
      const ang = Math.atan2(q[1] - r[1], q[0] - r[0]);
      return [p[0] - Math.sin(ang) * 40 * side, p[1] + Math.cos(ang) * 40 * side];
    });
    for (const [w, col] of [[26, TINK], [14, WOOD.rail]]) {
      smoothOpen(ctx, off);
      ctx.lineWidth = w;
      ctx.strokeStyle = col;
      ctx.stroke();
    }
  }
}

function alongPath(pts, t) {
  const segs = [];
  let total = 0;
  for (let i = 0; i < pts.length - 1; i++) {
    const l = Math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]);
    segs.push(l);
    total += l;
  }
  let d = t * total;
  for (let i = 0; i < segs.length; i++) {
    if (d <= segs[i] || i === segs.length - 1) {
      const k = Math.min(1, d / segs[i]);
      const a = pts[i], b = pts[i + 1];
      return { x: a[0] + (b[0] - a[0]) * k, y: a[1] + (b[1] - a[1]) * k, ang: Math.atan2(b[1] - a[1], b[0] - a[0]) };
    }
    d -= segs[i];
  }
}

function drawBufferStop(ctx, x, y, ang) {
  // a wooden beam across the end of the track, so it stops on purpose
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(ang);
  roundRectPath(ctx, -18, -74, 36, 148, 10);
  ctx.lineWidth = 18;
  ctx.strokeStyle = TINK;
  ctx.stroke();
  ctx.fillStyle = WOOD.plank;
  ctx.fill();
  for (const py of [-50, 50]) {
    ctx.beginPath();
    ctx.arc(0, py, 9, 0, Math.PI * 2);
    ctx.fillStyle = WOOD.metalHi;
    ctx.fill();
  }
  ctx.restore();
}

function drawMineShaft(ctx, rng, x, y, s) {
  // An irregular cave mouth in the rock, not a box: a ragged dark opening with
  // a ring of boulders, glowing from deep inside. Two timber props at the lip
  // and the ladder going down are what say "mine".
  fillEllipse(ctx, x, y + 24 * s, 220 * s, 150 * s, 'rgba(0,0,0,0.32)');
  const mouth = blobPts(x, y, 150 * s, 110 * s, rng, { n: 10, wob: 0.24 });
  strokePts(ctx, mouth, 22, TINK);
  fillPts(ctx, mouth, '#140705');
  ctx.save();
  smoothClosed(ctx, mouth);
  ctx.clip();
  fillEllipse(ctx, x, y + 70 * s, 130 * s, 80 * s, '#7A2A0E');
  fillEllipse(ctx, x, y + 80 * s, 90 * s, 50 * s, CINDER.lava);
  fillEllipse(ctx, x, y + 86 * s, 46 * s, 22 * s, CINDER.core);
  // ladder going down into the glow
  for (const lx of [x - 40 * s, x + 40 * s]) {
    ctx.beginPath();
    ctx.moveTo(lx, y - 110 * s);
    ctx.lineTo(lx * 0.9 + x * 0.1, y + 90 * s);
    ctx.lineWidth = 22 * s;
    ctx.strokeStyle = TINK;
    ctx.stroke();
    ctx.lineWidth = 12 * s;
    ctx.strokeStyle = WOOD.plankHi;
    ctx.stroke();
  }
  for (let r = 0; r < 3; r++) {            // three thick rungs: they must survive phone size
    const ry = y - 56 * s + r * 56 * s, k = 1 - r * 0.04;
    ctx.beginPath();
    ctx.moveTo(x - 40 * s * k, ry);
    ctx.lineTo(x + 40 * s * k, ry);
    ctx.lineWidth = 20 * s;
    ctx.strokeStyle = TINK;
    ctx.stroke();
    ctx.lineWidth = 11 * s;
    ctx.strokeStyle = WOOD.plankHi;
    ctx.stroke();
  }
  ctx.restore();

  // boulders around the mouth, bigger at the back
  for (let i = 0; i < 9; i++) {
    const a = (i / 9) * Math.PI * 2 + rng.range(-0.1, 0.1);
    const back = Math.sin(a) < 0 ? 1.25 : 0.95;
    const rx = x + Math.cos(a) * 158 * s, ry = y + Math.sin(a) * 116 * s;
    const r = rng.range(30, 44) * s * back;
    const p = blobPts(rx, ry, r, r * 0.82, rng, { n: 7, wob: 0.2 });
    strokePts(ctx, p, 12, TINK);
    fillPts(ctx, p, i % 2 ? CINDER.slab : CINDER.slabHi);
    fillEllipse(ctx, rx - r * 0.25, ry - r * 0.3, r * 0.4, r * 0.2, '#A06A52', -0.3);
  }

  // two timber props leaning over the lip
  for (const side of [-1, 1]) {
    const bx = x + side * 120 * s, by = y - 96 * s;
    ctx.beginPath();
    ctx.moveTo(bx, by + 20 * s);
    ctx.lineTo(bx - side * 34 * s, by - 70 * s);
    ctx.lineCap = 'round';
    ctx.lineWidth = 34 * s;
    ctx.strokeStyle = TINK;
    ctx.stroke();
    ctx.lineWidth = 20 * s;
    ctx.strokeStyle = WOOD.plank;
    ctx.stroke();
  }
  ctx.beginPath();
  ctx.moveTo(x - 150 * s, y - 166 * s);
  ctx.lineTo(x + 150 * s, y - 166 * s);
  ctx.lineCap = 'round';
  ctx.lineWidth = 34 * s;
  ctx.strokeStyle = TINK;
  ctx.stroke();
  ctx.lineWidth = 20 * s;
  ctx.strokeStyle = WOOD.plankHi;
  ctx.stroke();
}

function drawMinecart(ctx, rng, x, y, s, ang) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(ang);
  fillEllipse(ctx, 0, 10 * s, 96 * s, 60 * s, 'rgba(0,0,0,0.3)');
  for (const [wx, wy] of [[-56, -46], [56, -46], [-56, 46], [56, 46]]) {
    ctx.beginPath();
    ctx.arc(wx * s, wy * s, 16 * s, 0, Math.PI * 2);
    ctx.lineWidth = 12;
    ctx.strokeStyle = TINK;
    ctx.stroke();
    ctx.fillStyle = WOOD.railLo;
    ctx.fill();
  }
  roundRectPath(ctx, -82 * s, -54 * s, 164 * s, 108 * s, 14 * s);
  ctx.lineWidth = 20;
  ctx.strokeStyle = TINK;
  ctx.stroke();
  ctx.fillStyle = WOOD.metal;
  ctx.fill();
  roundRectPath(ctx, -64 * s, -38 * s, 128 * s, 76 * s, 10 * s);
  ctx.fillStyle = '#2A1A16';
  ctx.fill();
  ctx.restore();
  // one glowing heap of cinders in the cart - a single shape reads at phone size
  const heap = blobPts(x, y, 58 * s, 40 * s, rng, { n: 8, wob: 0.18 });
  strokePts(ctx, heap, 10, TINK);
  fillPts(ctx, heap, CINDER.ember);
  fillEllipse(ctx, x - 14 * s, y - 10 * s, 26 * s, 14 * s, CINDER.core, -0.3);
}

function paintCinderMine(ctx, rng, kind) {
  // Calm ground and one big focal cave (v6, after the ChatGPT reference): the
  // v1-v5 slabs filled the tile with noise and the mine got lost in it.
  ctx.fillStyle = CINDER.base;
  ctx.fillRect(0, 0, S, S);
  mottle(ctx, rng, [CINDER.light, CINDER.dark], 7, 130, 240);

  // kind = how many carts (1-2); the track stays inside the tile and ends at a buffer stop.
  const layouts = {
    1: { cave: [470, 440], track: [[540, 640], [610, 760], [690, 880]], carts: [0.55], crack: [[90, 700], [300, 900]] },
    2: { cave: [420, 440], track: [[520, 640], [650, 700], [790, 760], [890, 850]], carts: [0.33, 0.78], crack: [[700, 90], [930, 300]] },
  };
  const L = layouts[kind];
  cinderCrack(ctx, rng, L.crack[0], L.crack[1]);
  // a few scattered stones, small and quiet
  const stones = placePoints(rng, 5, 220, 110, S - 110, [L.cave, ...L.track]);
  for (const [x, y] of stones) {
    const r = rng.range(20, 30);
    const p = blobPts(x, y, r, r * 0.75, rng, { n: 6, wob: 0.2 });
    strokePts(ctx, p, 9, TINK);
    fillPts(ctx, p, CINDER.slab);
  }
  drawRails(ctx, L.track);
  const end = alongPath(L.track, 1);
  drawBufferStop(ctx, end.x + Math.cos(end.ang) * 30, end.y + Math.sin(end.ang) * 30, end.ang);
  drawMineShaft(ctx, rng, L.cave[0], L.cave[1], 1.32);
  for (const t of L.carts) {
    const c = alongPath(L.track, t);
    drawMinecart(ctx, rng, c.x, c.y, 1.0, c.ang);
  }
}

// =====================================================================
// HEARTBEET PATCH - wild, not a farm: no rows, no bed. Hearts half-buried in
// red-veined soil, horn-curled leaves, a thorny vine. Mirrored only.
// =====================================================================
const BEET = {
  soil: '#3A2041', soilLight: '#472A50', soilDark: '#2E1835',
  vein: '#C43D7C', veinHi: '#F884B6', clod: '#4B2C56', clodHi: '#5E3A6A',
  bulb: '#E0303F', bulbHi: '#FF8090', bulbLo: '#9E1C2E', bulbVein: '#B02236',
  leaf: '#E4458B', leafHi: '#F884B6', leafLo: '#B32E6D',
  thorn: '#2A1630', thornHi: '#6A3F78',
};

function heartPath(ctx, x, y, w, h) {
  // a heart centred on (x, y), w wide and h tall, point at the bottom
  ctx.beginPath();
  ctx.moveTo(x, y + h * 0.5);
  ctx.bezierCurveTo(x - w * 0.62, y + h * 0.05, x - w * 0.62, y - h * 0.62, x - w * 0.22, y - h * 0.5);
  ctx.bezierCurveTo(x - w * 0.08, y - h * 0.46, x, y - h * 0.36, x, y - h * 0.26);
  ctx.bezierCurveTo(x, y - h * 0.36, x + w * 0.08, y - h * 0.46, x + w * 0.22, y - h * 0.5);
  ctx.bezierCurveTo(x + w * 0.62, y - h * 0.62, x + w * 0.62, y + h * 0.05, x, y + h * 0.5);
  ctx.closePath();
}

function hornLeaf(ctx, x, y, ang, len, wid, curl, fill = BEET.leaf, out = 13, ink = TINK) {
  // a leaf that sweeps out and curls back at the tip, like a horn
  const ca = Math.cos(ang), sa = Math.sin(ang);
  const P = (u, v) => [x + ca * u - sa * v, y + sa * u + ca * v];
  const tip = P(len, curl * len * 0.35);
  const o1 = P(len * 0.45, -wid * 1.1), o2 = P(len * 0.95, -wid * 0.2 + curl * len * 0.1);
  const i1 = P(len * 0.85, wid * 0.5 + curl * len * 0.25), i2 = P(len * 0.35, wid * 0.8);
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.bezierCurveTo(o1[0], o1[1], o2[0], o2[1], tip[0], tip[1]);
  ctx.bezierCurveTo(i1[0], i1[1], i2[0], i2[1], x, y);
  ctx.closePath();
  ctx.lineJoin = 'round';
  ctx.lineWidth = out;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.fillStyle = fill;
  ctx.fill();
  const m1 = P(len * 0.5, -wid * 0.1), m2 = P(len * 0.8, curl * len * 0.12);
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.quadraticCurveTo(m1[0], m1[1], m2[0], m2[1]);
  ctx.lineWidth = out * 0.3;
  ctx.strokeStyle = BEET.leafLo;
  ctx.stroke();
}

// A drop of blood running down a beet, with a little pool under it.
function bloodDrip(ctx, x, y, len, s, ink = TINK) {
  ctx.lineCap = 'round';
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.quadraticCurveTo(x - 4 * s, y + len * 0.5, x, y + len);
  ctx.lineWidth = 16 * s;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.lineWidth = 9 * s;
  ctx.strokeStyle = '#E0122E';
  ctx.stroke();
  // the drop itself
  const dy = y + len + 6 * s;
  ctx.beginPath();
  ctx.moveTo(x, dy - 16 * s);
  ctx.bezierCurveTo(x + 13 * s, dy, x + 11 * s, dy + 16 * s, x, dy + 16 * s);
  ctx.bezierCurveTo(x - 11 * s, dy + 16 * s, x - 13 * s, dy, x, dy - 16 * s);
  ctx.closePath();
  ctx.lineWidth = 7 * s;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.fillStyle = '#E0122E';
  ctx.fill();
  fillEllipse(ctx, x - 3 * s, dy + 4 * s, 3 * s, 5 * s, '#FF8A96');
}

// v8 (Aleksa's idea): a real heart, not a Valentine one, growing like a beet.
// The blood vessels on top ARE the stalks - the aorta (red) and the vena cava
// (purple) rise as thick tubes and end in leaves - and a curly taproot hangs
// below so it still reads as a vegetable.
function anatomicalHeartPath(ctx, x, y, s) {
  ctx.beginPath();
  ctx.moveTo(x + 14 * s, y + 78 * s);                                       // apex, low and a bit right
  ctx.bezierCurveTo(x - 40 * s, y + 52 * s, x - 78 * s, y + 6 * s, x - 70 * s, y - 30 * s);
  ctx.bezierCurveTo(x - 64 * s, y - 62 * s, x - 34 * s, y - 70 * s, x - 10 * s, y - 56 * s);
  ctx.bezierCurveTo(x + 14 * s, y - 70 * s, x + 64 * s, y - 64 * s, x + 70 * s, y - 24 * s);
  ctx.bezierCurveTo(x + 76 * s, y + 18 * s, x + 54 * s, y + 56 * s, x + 14 * s, y + 78 * s);
  ctx.closePath();
}

function heartVessel(ctx, pts, fill, hi, w, ink) {
  for (const [lw, col] of [[w + 16, ink], [w, fill]]) {
    smoothOpen(ctx, pts);
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';
    ctx.lineWidth = lw;
    ctx.strokeStyle = col;
    ctx.stroke();
  }
  smoothOpen(ctx, pts.slice(0, Math.max(2, pts.length - 1)));
  ctx.lineWidth = w * 0.28;
  ctx.strokeStyle = hi;
  ctx.stroke();
}

function drawAnatomicalHeart(ctx, x, y, s, ink, rng) {
  const red = '#D8283E', redHi = '#FF7A88', redLo = '#9E1A2E';
  const purple = '#7A2E78', purpleHi = '#B05AAE';
  const leafMag = BEET.leaf, leafLo = BEET.leafLo;
  const wob = rng ? rng.range(-0.15, 0.15) : 0;

  // taproot first, so the body sits on it
  ctx.lineCap = 'round';
  for (const [lw, col] of [[18 * s, ink], [8 * s, redLo]]) {
    ctx.beginPath();
    ctx.moveTo(x + 14 * s, y + 74 * s);
    ctx.bezierCurveTo(x + 18 * s, y + 100 * s, x - 4 * s, y + 104 * s, x + 6 * s, y + 122 * s);
    ctx.lineWidth = lw;
    ctx.strokeStyle = col;
    ctx.stroke();
  }

  // vessels behind the body, ending in leaves
  const vena = [[x + 36 * s, y - 40 * s], [x + 46 * s, y - 92 * s], [x + 66 * s, y - 130 * s]];
  const aorta = [[x - 6 * s, y - 46 * s], [x - 10 * s, y - 104 * s], [x - 36 * s, y - 136 * s], [x - 66 * s, y - 128 * s]];
  const small = [[x - 40 * s, y - 40 * s], [x - 56 * s, y - 82 * s]];
  heartVessel(ctx, small, red, redHi, 16 * s, ink);
  heartVessel(ctx, vena, purple, purpleHi, 26 * s, ink);
  heartVessel(ctx, aorta, red, redHi, 30 * s, ink);
  hornLeaf(ctx, x + 64 * s, y - 128 * s, -Math.PI / 2 + 0.5 + wob, 70 * s, 30 * s, 0.9, leafLo, 13 * s, ink);
  hornLeaf(ctx, x - 66 * s, y - 126 * s, Math.PI + 0.35 + wob, 76 * s, 32 * s, -0.9, leafMag, 13 * s, ink);
  hornLeaf(ctx, x - 56 * s, y - 80 * s, -Math.PI / 2 - 0.5, 50 * s, 22 * s, -0.8, leafMag, 11 * s, ink);

  // the body: red, with the right side shaded purple like a vein-dark ventricle
  anatomicalHeartPath(ctx, x, y, s);
  ctx.lineJoin = 'round';
  ctx.lineWidth = 18 * s;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.fillStyle = red;
  ctx.fill();
  ctx.save();
  anatomicalHeartPath(ctx, x, y, s);
  ctx.clip();
  fillEllipse(ctx, x + 56 * s, y + 6 * s, 50 * s, 80 * s, purple, 0.25);
  fillEllipse(ctx, x + 8 * s, y + 60 * s, 70 * s, 30 * s, redLo);
  fillEllipse(ctx, x - 38 * s, y - 34 * s, 20 * s, 12 * s, redHi, -0.6);
  // the groove between the chambers
  ctx.beginPath();
  ctx.moveTo(x + 30 * s, y - 52 * s);
  ctx.bezierCurveTo(x + 10 * s, y - 10 * s, x + 26 * s, y + 30 * s, x + 12 * s, y + 74 * s);
  ctx.lineWidth = 7 * s;
  ctx.strokeStyle = redLo;
  ctx.stroke();
  ctx.restore();
}

// v9 - drawn after Aleksa's reference (2026-12-03): a plump heart body that
// tapers into a thin beet root, one thick aorta on top with stubby branches,
// and two broad leaves sprouting beside it.
const HB = {
  body: '#D8203E', shade: '#A01A40', vein: '#9E1432', hi: '#FF8A9A',
  aorta: '#F0485E', aortaHi: '#FF8A98', leaf: '#E4458B', leafLo: '#B32E6D', rib: '#9E2460',
};

function heartbeetBodyPath(ctx, x, y, s) {
  ctx.beginPath();
  ctx.moveTo(x + 4 * s, y + 74 * s);                                              // where the root starts
  ctx.bezierCurveTo(x - 34 * s, y + 52 * s, x - 80 * s, y + 22 * s, x - 78 * s, y - 20 * s);
  ctx.bezierCurveTo(x - 76 * s, y - 54 * s, x - 48 * s, y - 70 * s, x - 24 * s, y - 60 * s);   // small left lobe
  ctx.bezierCurveTo(x - 14 * s, y - 56 * s, x - 6 * s, y - 58 * s, x, y - 62 * s);
  ctx.bezierCurveTo(x + 22 * s, y - 76 * s, x + 74 * s, y - 70 * s, x + 78 * s, y - 24 * s);   // big right lobe
  ctx.bezierCurveTo(x + 82 * s, y + 18 * s, x + 44 * s, y + 52 * s, x + 4 * s, y + 74 * s);
  ctx.closePath();
}

function broadLeaf(ctx, x, y, ang, len, wid, fill, ink, out) {
  const ca = Math.cos(ang), sa = Math.sin(ang);
  const P = (u, v) => [x + ca * u - sa * v, y + sa * u + ca * v];
  const tip = P(len, 0), a1 = P(len * 0.35, -wid), a2 = P(len * 0.85, -wid * 0.7), b1 = P(len * 0.85, wid * 0.7), b2 = P(len * 0.35, wid);
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.bezierCurveTo(a1[0], a1[1], a2[0], a2[1], tip[0], tip[1]);
  ctx.bezierCurveTo(b1[0], b1[1], b2[0], b2[1], x, y);
  ctx.closePath();
  ctx.lineJoin = 'round';
  ctx.lineWidth = out;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.fillStyle = fill;
  ctx.fill();
  const m = P(len * 0.75, 0);
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.lineTo(m[0], m[1]);
  ctx.lineWidth = out * 0.35;
  ctx.strokeStyle = HB.rib;
  ctx.stroke();
}

function tube(ctx, pts, w, fill, ink, out) {
  for (const [lw, col] of [[w + out * 2, ink], [w, fill]]) {
    smoothOpen(ctx, pts);
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';
    ctx.lineWidth = lw;
    ctx.strokeStyle = col;
    ctx.stroke();
  }
}

function drawHeartbeet9(ctx, x, y, s, ink, out) {
  // root first, the body sits on it
  for (const [lw, col] of [[(10 + out) * s, ink], [9 * s, HB.shade]]) {
    ctx.beginPath();
    ctx.moveTo(x + 4 * s, y + 66 * s);
    ctx.bezierCurveTo(x + 10 * s, y + 92 * s, x - 8 * s, y + 100 * s, x + 2 * s, y + 118 * s);
    ctx.lineCap = 'round';
    ctx.lineWidth = lw;
    ctx.strokeStyle = col;
    ctx.stroke();
  }
  // leaves on a short stem, left of the aorta
  tube(ctx, [[x - 4 * s, y - 60 * s], [x - 14 * s, y - 88 * s], [x - 28 * s, y - 102 * s]], 9 * s, HB.leafLo, ink, out * 0.5 * s);
  broadLeaf(ctx, x - 28 * s, y - 102 * s, -Math.PI * 0.82, 74 * s, 30 * s, HB.leafLo, ink, out * s);
  broadLeaf(ctx, x - 26 * s, y - 104 * s, -Math.PI * 0.62, 84 * s, 34 * s, HB.leaf, ink, out * s);
  // the aorta: a thick trunk arching right, with two stubby branches
  tube(ctx, [[x + 10 * s, y - 104 * s], [x + 14 * s, y - 130 * s]], 18 * s, HB.aorta, ink, out * 0.5 * s);
  tube(ctx, [[x + 34 * s, y - 112 * s], [x + 44 * s, y - 136 * s]], 16 * s, HB.aorta, ink, out * 0.5 * s);
  tube(ctx, [[x + 4 * s, y - 52 * s], [x + 6 * s, y - 92 * s], [x + 22 * s, y - 110 * s], [x + 52 * s, y - 112 * s]], 30 * s, HB.aorta, ink, out * 0.5 * s);
  ctx.beginPath();
  ctx.moveTo(x - 2 * s, y - 60 * s);
  ctx.quadraticCurveTo(x - 2 * s, y - 92 * s, x + 14 * s, y - 104 * s);
  ctx.lineWidth = 7 * s;
  ctx.strokeStyle = HB.aortaHi;
  ctx.stroke();

  // the body
  heartbeetBodyPath(ctx, x, y, s);
  ctx.lineJoin = 'round';
  ctx.lineWidth = out * s;
  ctx.strokeStyle = ink;
  ctx.stroke();
  ctx.fillStyle = HB.body;
  ctx.fill();
  ctx.save();
  heartbeetBodyPath(ctx, x, y, s);
  ctx.clip();
  fillEllipse(ctx, x + 48 * s, y + 30 * s, 64 * s, 60 * s, HB.shade, 0.5);       // darker lower right
  fillEllipse(ctx, x - 44 * s, y - 32 * s, 16 * s, 11 * s, HB.hi, -0.6);         // one highlight
  ctx.lineCap = 'round';
  ctx.lineWidth = 9 * s;
  ctx.strokeStyle = HB.vein;
  ctx.beginPath();                                                                // veins
  ctx.moveTo(x + 6 * s, y - 50 * s);
  ctx.bezierCurveTo(x - 6 * s, y - 10 * s, x + 14 * s, y + 20 * s, x - 6 * s, y + 60 * s);
  ctx.moveTo(x + 4 * s, y - 14 * s);
  ctx.quadraticCurveTo(x + 34 * s, y - 24 * s, x + 48 * s, y - 50 * s);
  ctx.moveTo(x + 4 * s, y + 24 * s);
  ctx.quadraticCurveTo(x - 30 * s, y + 18 * s, x - 52 * s, y - 2 * s);
  ctx.stroke();
  ctx.restore();
}

function drawHeartbeet(ctx, rng, x, y, s) {
  fillEllipse(ctx, x, y + 52 * s, 96 * s, 30 * s, 'rgba(0,0,0,0.28)');
  drawHeartbeet9(ctx, x, y, s * 1.1, TINK, 13);

  // clods over the bottom: half-buried, not planted in a row
  for (let i = 0; i < 4; i++) {
    const cx = x + (i - 1.5) * 34 * s + rng.range(-6, 6) * s, cy = y + 58 * s + rng.range(-4, 6) * s;
    const p = blobPts(cx, cy, 26 * s, 18 * s, rng, { n: 7, wob: 0.2 });
    strokePts(ctx, p, 9, TINK);
    fillPts(ctx, p, i % 2 ? BEET.clod : BEET.clodHi);
  }

  // about half the beets bleed: a drop runs down the side of the root, over
  // the clods, into a small pool on the ground
  if (rng() < 0.55) {
    const side = rng.sign(), dx = x + side * 52 * s;
    fillEllipse(ctx, dx + side * 6 * s, y + 104 * s, 30 * s, 9 * s, '#8C0F22');
    bloodDrip(ctx, dx, y + 4 * s, 70 * s, s * 1.15);
  }
}

function beetVeins(ctx, rng) {
  const lines = [];
  const start = [rng.range(60, 200), rng.range(60, 300)];
  const main = jagged(rng, start, [rng.range(780, 960), rng.range(700, 960)], 7, 50);
  lines.push(main);
  for (let i = 2; i < main.length - 1; i += 2) {
    const p = main[i], a = rng.range(0, Math.PI * 2), l = rng.range(120, 220);
    lines.push(jagged(rng, p, [p[0] + Math.cos(a) * l, p[1] + Math.sin(a) * l], 3, 24));
  }
  for (const l of lines) taperedStroke(ctx, l, 12, 4, BEET.vein);
  for (const l of lines) taperedStroke(ctx, l, 4, 1.5, BEET.veinHi);
}

function thornVine(ctx, rng, pts) {
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  for (const [w, col] of [[30, TINK], [14, BEET.thorn]]) {
    smoothOpen(ctx, pts);
    ctx.lineWidth = w;
    ctx.strokeStyle = col;
    ctx.stroke();
  }
  // thorns along the vine
  for (let i = 0; i < pts.length - 1; i++) {
    const [a, b] = [pts[i], pts[i + 1]];
    for (const t of [0.3, 0.7]) {
      const x = a[0] + (b[0] - a[0]) * t, y = a[1] + (b[1] - a[1]) * t;
      const ang = Math.atan2(b[1] - a[1], b[0] - a[0]) + (t < 0.5 ? -1 : 1) * Math.PI / 2;
      const tip = [x + Math.cos(ang) * 30, y + Math.sin(ang) * 30];
      ctx.beginPath();
      ctx.moveTo(x - Math.cos(ang + Math.PI / 2) * 9, y - Math.sin(ang + Math.PI / 2) * 9);
      ctx.lineTo(tip[0], tip[1]);
      ctx.lineTo(x + Math.cos(ang + Math.PI / 2) * 9, y + Math.sin(ang + Math.PI / 2) * 9);
      ctx.closePath();
      ctx.lineWidth = 8;
      ctx.strokeStyle = TINK;
      ctx.stroke();
      ctx.fillStyle = BEET.thornHi;
      ctx.fill();
    }
  }
}

function paintHeartbeetPatch(ctx, rng, kind) {
  ctx.fillStyle = BEET.soil;
  ctx.fillRect(0, 0, S, S);
  mottle(ctx, rng, [BEET.soilLight, BEET.soilDark], 7, 130, 240);
  // a few loose clods - few, so the beets stay the focus
  for (let i = 0; i < 4; i++) {
    const x = rng.range(90, S - 90), y = rng.range(90, S - 90), r = rng.range(16, 26);
    const p = blobPts(x, y, r, r * 0.7, rng, { n: 7, wob: 0.2 });
    strokePts(ctx, p, 8, TINK);
    fillPts(ctx, p, BEET.clod);
  }

  // kind = how many beets (2-4). Fewer beets grow bigger; placement is random
  // but spaced, sorted top to bottom so the nearer ones overlap the farther ones.
  const count = kind;
  const size = { 2: 1.5, 3: 1.25, 4: 1.08 }[count];
  const spots = placePoints(rng, count, { 2: 400, 3: 330, 4: 290 }[count], 290, S - 290)
    .sort((a, b) => a[1] - b[1]);
  // one or two short thorn vines that start and end inside the tile
  const vines = rng() < 0.5 ? 1 : 2;
  for (let v = 0; v < vines; v++) {
    const [x0, y0] = placePoints(rng, 1, 260, 150, 650, spots)[0] || [200, 200], a = rng.range(-0.4, 0.4);
    const pts = [0, 1, 2, 3].map(i => [x0 + Math.cos(a) * i * 95, y0 + Math.sin(a) * i * 95 + (i % 2 ? -34 : 20)]);
    thornVine(ctx, rng, pts);
  }
  for (const [x, y] of spots) drawHeartbeet(ctx, rng, x, y + 60 * size, size * rng.range(0.88, 1.06));
}

// =====================================================================
// ICONS (256 frame, same rules as icons.js)
// =====================================================================
const RES_ICONS = {
  cinders(ctx) {                        // a small pile of coal with glowing cracks
    const chunk = (pts, crack) => {
      ink(ctx, poly(pts), '#3E3330');
      line(ctx, crack, IC.ember, 12);
      line(ctx, crack, IC.emberHi, 4);
    };
    chunk([[40, 196], [56, 140], [104, 122], [140, 160], [128, 214], [70, 222]], [[66, 196], [92, 166], [86, 146]]);
    chunk([[124, 210], [134, 150], [184, 132], [222, 168], [212, 216], [160, 226]], [[150, 200], [176, 176], [204, 186]]);
    chunk([[80, 136], [96, 82], [146, 62], [182, 100], [168, 150], [114, 156]], [[110, 136], [128, 110], [154, 118]]);
    line(ctx, [[196, 70], [212, 52]], IC.emberHi, 9);
    ink(ctx, circle(204, 60, 7), IC.ember, 0);
  },
  souls(ctx) {                          // a ghostly wisp curling upward like a flame
    ink(ctx, c => {
      c.moveTo(128, 232);
      c.bezierCurveTo(70, 226, 50, 168, 82, 128);
      c.bezierCurveTo(98, 108, 94, 78, 112, 40);
      c.bezierCurveTo(118, 78, 146, 88, 160, 112);
      c.bezierCurveTo(196, 158, 186, 228, 128, 232);
      c.closePath();
    }, IC.soul);
    ink(ctx, c => {
      c.moveTo(128, 204);
      c.bezierCurveTo(100, 200, 94, 166, 112, 144);
      c.bezierCurveTo(118, 160, 138, 168, 144, 180);
      c.bezierCurveTo(150, 196, 142, 204, 128, 204);
      c.closePath();
    }, IC.soulHi, 0);
  },
  heartbeets(ctx) {                     // a real heart growing like a beet: vessels as stalks
    drawHeartbeet9(ctx, 130, 160, 0.78, INK, OUT / 0.78);   // keep the icon outline at OUT despite the scale
  },
};

// Luxury = the base resource made precious: a gold rim and a sparkle around
// an item drawn in the same colour family.
function luxuryRim(ctx, draw) {
  ink(ctx, circle(128, 132, 112), null, OUT + 22);
  ctx.beginPath();
  ctx.arc(128, 132, 112, 0, Math.PI * 2);
  ctx.lineWidth = 18;
  ctx.strokeStyle = IC.gold;
  ctx.stroke();
  ctx.beginPath();
  ctx.arc(128, 132, 112, -2.4, -1.4);
  ctx.lineWidth = 6;
  ctx.strokeStyle = IC.goldHi;
  ctx.stroke();
  ctx.save();
  ctx.translate(128, 132);
  ctx.scale(0.74, 0.74);
  ctx.translate(-128, -128);
  draw(ctx);
  ctx.restore();
  line(ctx, [[214, 26], [214, 58]], IC.goldHi, 9);
  line(ctx, [[198, 42], [230, 42]], IC.goldHi, 9);
}

Object.assign(RES_ICONS, {
  hellfire(ctx) {                       // Cinders refined: a pure flame
    luxuryRim(ctx, c => {
      ink(c, c2 => {
        c2.moveTo(128, 232);
        c2.bezierCurveTo(60, 228, 50, 150, 96, 112);
        c2.bezierCurveTo(96, 140, 110, 146, 116, 140);
        c2.bezierCurveTo(108, 100, 126, 60, 150, 30);
        c2.bezierCurveTo(150, 80, 206, 110, 200, 170);
        c2.bezierCurveTo(196, 214, 164, 232, 128, 232);
        c2.closePath();
      }, IC.ember);
      ink(c, c2 => {
        c2.moveTo(130, 220);
        c2.bezierCurveTo(98, 216, 94, 176, 116, 150);
        c2.bezierCurveTo(118, 170, 134, 172, 142, 160);
        c2.bezierCurveTo(166, 180, 164, 220, 130, 220);
        c2.closePath();
      }, IC.emberHi, 0);
    });
  },
  ectoplasm(ctx) {                      // Souls refined: glowing goo in a vial
    luxuryRim(ctx, c => {
      ink(c, rrect(104, 34, 48, 30, 8), IC.boneLo);
      ink(c, c2 => {
        c2.moveTo(110, 62);
        c2.lineTo(146, 62);
        c2.lineTo(146, 100);
        c2.bezierCurveTo(196, 116, 206, 226, 128, 228);
        c2.bezierCurveTo(50, 226, 60, 116, 110, 100);
        c2.closePath();
      }, '#D8EEF0');
      ink(c, c2 => {
        c2.moveTo(72, 170);
        c2.bezierCurveTo(100, 150, 156, 190, 184, 166);
        c2.bezierCurveTo(186, 216, 160, 226, 128, 226);
        c2.bezierCurveTo(92, 226, 70, 210, 72, 170);
        c2.closePath();
      }, IC.soul, 0);
      ink(c, circle(108, 196, 10), IC.soulHi, 0);
      line(c, [[92, 126], [86, 156]], '#FFFFFF', 8);
    });
  },
  bloodwine(ctx) {                      // Heartbeets refined: a bottle of beet wine
    luxuryRim(ctx, c => {
      ink(c, rrect(112, 22, 32, 20, 6), IC.wax);
      ink(c, c2 => {
        c2.moveTo(114, 40);
        c2.lineTo(142, 40);
        c2.lineTo(142, 90);
        c2.bezierCurveTo(176, 102, 182, 120, 182, 146);
        c2.lineTo(182, 222);
        c2.lineTo(74, 222);
        c2.lineTo(74, 146);
        c2.bezierCurveTo(74, 120, 80, 102, 114, 90);
        c2.closePath();
      }, '#6E1430');
      ink(c, rrect(88, 142, 80, 54, 8), IC.paper);
      ink(c, c2 => { heartPath(c2, 128, 170, 40, 34); }, BEET.bulb, 6);
      line(c, [[90, 110], [88, 132]], '#B8446A', 8);
    });
  },
});

// Sin Tax (+4 Treasure), redrawn: a tax sack spilling gold coins, with a big
// horned stamp. The old sack alone did not read as money (ChatGPT review).
RES_ICONS.sin_tax = function (ctx) {
  ink(ctx, c => {
    c.moveTo(96, 74);
    c.bezierCurveTo(26, 112, 24, 222, 118, 226);
    c.bezierCurveTo(200, 228, 214, 128, 156, 74);
    c.closePath();
  }, IC.chest);
  ink(ctx, poly([[94, 78], [76, 38], [126, 58], [174, 38], [158, 78]]), IC.chestLo);
  line(ctx, [[92, 78], [160, 78]], IC.gold, 13);
  // the stamp: a red seal with horns
  ink(ctx, circle(118, 150, 38), IC.wax);
  ink(ctx, poly([[98, 140], [88, 110], [112, 132]]), IC.bone, 6);
  ink(ctx, poly([[138, 140], [148, 110], [124, 132]]), IC.bone, 6);
  ink(ctx, circle(118, 156, 12), IC.bone, 6);
  // coins spilling out at the bottom right
  for (const [x, y, r] of [[190, 196, 26], [216, 226, 22], [168, 230, 22]]) {
    ink(ctx, ellipse(x, y, r, r * 0.62), IC.gold);
    ink(ctx, ellipse(x, y - 2, r * 0.55, r * 0.3), IC.goldHi, 0);
  }
};

function renderResIcon(name) {
  const c = newCanvas(IS);
  RES_ICONS[name](c.getContext('2d'));
  return c;
}

// =====================================================================
// REVIEW SHEETS
// =====================================================================
const RES_TILES = [
  { name: 'cinder_a', type: 'G', paint: c => paintCinderMine(c, rngFrom(6101), 1) },
  { name: 'cinder_b', type: 'G', paint: c => paintCinderMine(c, rngFrom(6202), 2) },
  { name: 'heartbeet_a', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7101), 2) },
  { name: 'heartbeet_b', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7202), 3) },
  { name: 'heartbeet_c', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7303), 4) },
  { name: 'heartbeet_d', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7404), 3) },
];

function mockCard(iconCanvas, band, label) {
  const W = 220, H = 300;
  const c = newCanvas(W, H);
  const g = c.getContext('2d');
  roundRectPath(g, 6, 6, W - 12, H - 12, 18);
  g.fillStyle = '#EAD9B8';
  g.fill();
  g.lineWidth = 8;
  g.strokeStyle = INK;
  g.stroke();
  roundRectPath(g, 14, 14, W - 28, 34, 10);
  g.fillStyle = band;
  g.fill();
  g.drawImage(iconCanvas, 104, 104, 96, 96);
  g.fillStyle = '#3A1E14';
  g.font = 'bold 64px sans-serif';
  g.textAlign = 'right';
  g.textBaseline = 'middle';
  g.fillText(label, 100, 154);
  g.font = 'bold 26px sans-serif';
  g.textAlign = 'center';
  g.fillText('PACT', W / 2, 250);
  return c;
}

async function previewResourcesV1() {
  const out = [];

  // 1. the four new tiles, big
  const tiles = RES_TILES.map(d => ({ ...d, canvas: renderTile(d) }));
  const big = newCanvas(1560, 1040);
  const bg = big.getContext('2d');
  bg.fillStyle = '#2A1A14';
  bg.fillRect(0, 0, 1560, 1040);
  tiles.forEach((t, i) => bg.drawImage(t.canvas, 10 + (i % 3) * 520, 10 + Math.floor(i / 3) * 520, 500, 500));
  await saveCanvas(big, '_v9_tiles.png');

  // 2. a mock board, old next to new, at the size the game shows tiles
  const base = TILESET.filter(d => d.type === 'P' || d.type === 'W' || d.type === 'M').map(d => ({ ...d, canvas: renderTile(d) }));
  const old = TILESET.filter(d => d.type === 'G' || d.type === 'F').map(d => ({ ...d, canvas: renderTile(d) }));
  const boardOld = renderBoard([...base, ...old], 61, 909);
  const boardNew = renderBoard([...base, ...tiles], 61, 909);
  const pair = newCanvas(610 * 2 + 30, 610);
  const pg = pair.getContext('2d');
  pg.fillStyle = '#2A1A14';
  pg.fillRect(0, 0, pair.width, pair.height);
  pg.drawImage(boardOld, 0, 0);
  pg.drawImage(boardNew, 640, 0);
  await saveCanvas(pair, '_v9_board_old_vs_new.png');

  // 3. icons big and small, plus mock pact cards
  const names = ['cinders', 'souls', 'heartbeets', 'hellfire', 'ectoplasm', 'bloodwine', 'sin_tax'];
  // Souls keeps the current ghost from icons.js (v1's faceless wisp read as a water drop).
  const icons = names.map(n => (n === 'souls' ? renderIcon('souls') : renderResIcon(n)));
  const sheet = newCanvas(256 * 7, 256 + 60 + 320);
  const sg = sheet.getContext('2d');
  sg.fillStyle = '#2A1A14';
  sg.fillRect(0, 0, sheet.width, sheet.height);
  icons.forEach((c, i) => {
    sg.drawImage(c, i * 256, 0, 256, 256);
    sg.drawImage(c, i * 256 + 112, 266, 32, 32);
  });
  const cards = [
    mockCard(icons[0], RES_COLOR.cinders, '+2'),
    mockCard(icons[1], RES_COLOR.souls, '+3'),
    mockCard(icons[2], RES_COLOR.heartbeets, '+2'),
  ];
  cards.forEach((c, i) => sg.drawImage(c, 120 + i * 300, 316));
  await saveCanvas(sheet, '_v9_icons_cards.png');

  // 4. real sizes: every icon at 24 and 32 px, on the sidebar brown and on a card
  const all = [...names, 'sin_tax'];
  const allIcons = all.map(n => (n === 'souls' ? renderIcon('souls') : renderResIcon(n)));
  const small = newCanvas(all.length * 90 + 20, 200);
  const sm = small.getContext('2d');
  sm.fillStyle = '#2A1A14';
  sm.fillRect(0, 0, small.width, 100);
  sm.fillStyle = '#EAD9B8';
  sm.fillRect(0, 100, small.width, 100);
  allIcons.forEach((c, i) => {
    const x = 20 + i * 90;
    sm.drawImage(mipDown(c, 32), x, 20);
    sm.drawImage(mipDown(c, 24), x + 44, 24);
    sm.drawImage(mipDown(c, 32), x, 120);
    sm.drawImage(mipDown(c, 24), x + 44, 124);
  });
  await saveCanvas(small, '_v9_icons_real_size.png');

  // 5. the board at phone size (22 px a tile) next to desktop (61 px)
  const phone = renderBoard([...base, ...tiles], 22, 909);
  const sizes = newCanvas(610 + 30 + 220, 610);
  const sz = sizes.getContext('2d');
  sz.fillStyle = '#2A1A14';
  sz.fillRect(0, 0, sizes.width, sizes.height);
  sz.drawImage(boardNew, 0, 0);
  sz.drawImage(phone, 640, 0);
  await saveCanvas(sizes, '_v9_board_desktop_phone.png');
  return 'saved';
}

// =====================================================================
// INTO THE SET
// =====================================================================
// The tiles keep the old file names (grove_*, field_*) so the game's terrain
// lists pick them up; Heartbeet adds field_c and field_d. Grove/Field are still
// the internal terrain names (TileType.Wood / Carrot).
for (let i = TILESET.length - 1; i >= 0; i--)
  if (TILESET[i].type === 'G' || TILESET[i].type === 'F') TILESET.splice(i, 1);
TILESET.push(
  { name: 'grove_a', type: 'G', paint: c => paintCinderMine(c, rngFrom(6101), 1) },
  { name: 'grove_b', type: 'G', paint: c => paintCinderMine(c, rngFrom(6202), 2) },
  { name: 'field_a', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7101), 2) },
  { name: 'field_b', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7202), 3) },
  { name: 'field_c', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7303), 4) },
  { name: 'field_d', type: 'F', paint: c => paintHeartbeetPatch(c, rngFrom(7404), 3) },
);

// New resource icons, plus the redrawn Ectoplasm (a vial) and Sin Tax (coins).
Object.assign(ICONS, {
  cinders: RES_ICONS.cinders,
  heartbeets: RES_ICONS.heartbeets,
  hellfire: RES_ICONS.hellfire,
  bloodwine: RES_ICONS.bloodwine,
  ectoplasm: RES_ICONS.ectoplasm,
  sin_tax: RES_ICONS.sin_tax,
});
