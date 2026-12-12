'use strict';
// Board props (Milestone D2): small objects strewn on empty Ashlands so the
// board is never bare. Each is drawn on a 256 canvas, upright (they are sprites
// standing on the tile, never rotated), and shown at about 14-18px on desktop -
// so: one bold silhouette, the shared ink outline, at most one highlight.
// No skulls on purpose: the skull is the Infamy icon and the board's corner mark.

const PS = 256;
const PROPC = {
  bone: '#EAD7B0', boneLo: '#BFA67C',
  horn: '#3A2A2E', hornHi: '#6B5257', hornTip: '#C9B48E',
  twig: '#4A2C20', twigHi: '#6B4330',
  coal: '#3A1A10', ember: '#FF7A1E', emberHi: '#FFD36B',
};

const PROPS = {
  bones(ctx) {                       // two crossed bones lying on the ground
    const bone = (x0, y0, x1, y1) => {
      const knob = (x, y) => {
        const a = Math.atan2(y1 - y0, x1 - x0) + Math.PI / 2;
        ink(ctx, circle(x + Math.cos(a) * 16, y + Math.sin(a) * 16, 17), PROPC.bone);
        ink(ctx, circle(x - Math.cos(a) * 16, y - Math.sin(a) * 16, 17), PROPC.bone);
      };
      knob(x0, y0); knob(x1, y1);
      line(ctx, [[x0, y0], [x1, y1]], INK, 40);
      line(ctx, [[x0, y0], [x1, y1]], PROPC.bone, 26);
      // cover the knob seams
      ink(ctx, circle(x0, y0, 14), PROPC.bone, 0);
      ink(ctx, circle(x1, y1, 14), PROPC.bone, 0);
    };
    bone(56, 176, 200, 120);
    bone(70, 110, 196, 190);
    line(ctx, [[96, 116], [150, 150]], PROPC.boneLo, 6);
  },

  horn(ctx) {                        // a broken devil horn
    ink(ctx, c => {
      c.moveTo(70, 200);
      c.bezierCurveTo(60, 120, 120, 60, 196, 56);
      c.bezierCurveTo(150, 84, 136, 130, 150, 200);
      c.closePath();
    }, PROPC.horn);
    // the broken base: a pale ring of bone
    ink(ctx, ellipse(110, 200, 42, 14), PROPC.hornTip);
    line(ctx, [[96, 160], [110, 110], [150, 76]], PROPC.hornHi, 9);
  },

  shrub(ctx) {                       // a dead thorn bush
    const branch = (pts, w) => { line(ctx, pts, INK, w + 14); };
    const fill = (pts, w) => { line(ctx, pts, PROPC.twig, w); };
    const all = [
      [[[128, 210], [126, 150], [110, 96]], 16],
      [[[126, 160], [170, 118], [196, 92]], 12],
      [[[124, 176], [82, 140], [60, 118]], 12],
      [[[112, 104], [86, 70]], 9],
      [[[168, 120], [182, 74]], 9],
      [[[84, 142], [70, 96]], 8],
    ];
    for (const [p, w] of all) branch(p, w);
    for (const [p, w] of all) fill(p, w);
    line(ctx, [[122, 196], [118, 140]], PROPC.twigHi, 5);
    ink(ctx, ellipse(128, 214, 36, 10), PROPC.twig);
  },

  embers(ctx) {                      // a little heap of glowing coals
    const coals = [[92, 170, 30], [150, 168, 34], [122, 136, 30], [184, 182, 22], [66, 188, 18]];
    for (const [x, y, r] of coals) ink(ctx, ellipse(x, y, r, r * 0.8), PROPC.coal);
    for (const [x, y, r] of coals) ink(ctx, ellipse(x - r * 0.15, y - r * 0.1, r * 0.5, r * 0.36), PROPC.ember, 0);
    ink(ctx, ellipse(116, 128, 9, 7), PROPC.emberHi, 0);
    ink(ctx, ellipse(146, 160, 10, 8), PROPC.emberHi, 0);
  },
};

function renderProp(name) {
  const c = newCanvas(PS);
  PROPS[name](c.getContext('2d'));
  return thickenOutline(c, 6);
}

// Review: each prop large, then on real Ashlands tiles at the size players see them.
async function previewProps() {
  const names = Object.keys(PROPS);
  const W = 1500, H = 760;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310';
  g.fillRect(0, 0, W, H);
  names.forEach((n, i) => g.drawImage(renderProp(n), 40 + i * 290, 30));

  // In context: an Ashlands tile with a prop in a top corner, at 3x of 61px and at 61px.
  const ash = TILESET.filter(t => t.type === 'P').map(renderTile);
  names.forEach((n, i) => {
    const tile = newCanvas(S);
    const tg = tile.getContext('2d');
    tg.drawImage(ash[i % ash.length], 0, 0);
    const p = renderProp(n), size = S * 0.28;
    const x = i % 2 ? S * 0.62 : S * 0.10, y = S * 0.12;
    tg.globalAlpha = 0.35;                      // the shadow the game adds
    tg.fillStyle = '#000';
    tg.beginPath(); tg.ellipse(x + size / 2, y + size * 0.9, size * 0.42, size * 0.12, 0, 0, Math.PI * 2); tg.fill();
    tg.globalAlpha = 1;
    tg.drawImage(p, x, y, size, size);
    g.drawImage(mipDown(tile, 183), 40 + i * 290, 330);
    g.drawImage(mipDown(tile, 61), 40 + i * 290, 540);
  });
  document.body.appendChild(sheet);
  if (location.search.includes('save')) await saveCanvas(sheet, '_sheet_props.png');
  return sheet;
}

async function exportProps() {
  for (const n of Object.keys(PROPS)) await saveCanvas(renderProp(n), 'prop_' + n + '.png');
  document.title = 'PROPS DONE';
}
