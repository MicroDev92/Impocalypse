'use strict';
// UI icons. Each is drawn on a 256 canvas with a transparent background and is
// shown at roughly 26-32px in the sidebars, so one rendered pixel is ~9 source
// pixels: every icon is one bold silhouette, a 14px ink outline and at most two
// interior details. Anything finer disappears.

const IS = 256;
const IC = {
  gold: '#F2B53C', goldHi: '#FFE08A', goldLo: '#B9781F',
  bone: '#F3E3C3', boneLo: '#CDB58E',
  ember: '#FF8A2A', emberHi: '#FFD36B',
  wood: '#6B4330', woodLo: '#4A2C20', woodEnd: '#D9A066',
  root: '#E0443A', rootLo: '#A82C2C', leaf: '#6DBB4E', leafLo: '#3F8436',
  soul: '#7FE8D2', soulHi: '#D9FFF5', soulLo: '#3FB79F',
  silk: '#A45BD6', silkHi: '#D2A2F2', silkLo: '#6E3A9C',
  wine: '#C2356E', wineHi: '#F07AA6',
  ecto: '#9BE35A', ectoHi: '#DEFFAE', ectoLo: '#5FA833',
  stone: '#8A7F92', stoneLo: '#5B5263', stoneHi: '#B4A9BC',
  tile: '#C96A35', tileHi: '#E18B50', tileLo: '#8E4322',
  paper: '#F0D49A', paperLo: '#C9A566', wax: '#C8322F',
  chest: '#8A5230', chestLo: '#5E3520',
};
const OUT = 14;

// Fill a path, then outline it in ink. `build` only builds the path.
function ink(ctx, build, fill, width = OUT) {
  ctx.beginPath();
  build(ctx);
  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';
  if (fill) { ctx.fillStyle = fill; ctx.fill(); }
  if (width > 0) { ctx.lineWidth = width; ctx.strokeStyle = INK; ctx.stroke(); }
}
const poly = pts => ctx => { pts.forEach((p, i) => (i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1]))); ctx.closePath(); };
const circle = (x, y, r) => ctx => ctx.arc(x, y, r, 0, Math.PI * 2);
const ellipse = (x, y, rx, ry, rot = 0) => ctx => ctx.ellipse(x, y, rx, ry, rot, 0, Math.PI * 2);
const rrect = (x, y, w, h, r) => ctx => {
  ctx.moveTo(x + r, y);
  ctx.arcTo(x + w, y, x + w, y + h, r);
  ctx.arcTo(x + w, y + h, x, y + h, r);
  ctx.arcTo(x, y + h, x, y, r);
  ctx.arcTo(x, y, x + w, y, r);
  ctx.closePath();
};
function line(ctx, pts, color, width) {
  ctx.beginPath();
  pts.forEach((p, i) => (i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1])));
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  ctx.lineWidth = width;
  ctx.strokeStyle = color;
  ctx.stroke();
}

const ICONS = {
  // ---------- resources ----------
  charwood(ctx) {                       // a charred log with a glowing crack
    ctx.save();
    ctx.translate(128, 132);
    ctx.rotate(-0.42);
    ink(ctx, rrect(-104, -44, 190, 88, 40), IC.wood);
    line(ctx, [[-70, 20], [-20, 24], [30, 18]], IC.woodLo, 12);
    line(ctx, [[-66, -8], [-34, 6], [-10, -12], [22, 2]], IC.ember, 13);
    line(ctx, [[-60, -9], [-34, 4], [-12, -12]], IC.emberHi, 5);
    ink(ctx, ellipse(84, 0, 30, 44), IC.woodEnd);
    ink(ctx, ellipse(84, 0, 11, 18), null, 8);
    ctx.restore();
  },
  bloodroot(ctx) {                      // a fat red root with two leaves
    ink(ctx, poly([[128, 86], [86, 30], [60, 62], [100, 98]]), IC.leafLo);
    ink(ctx, poly([[132, 88], [150, 22], [196, 46], [164, 100]]), IC.leaf);
    ink(ctx, c => {
      c.moveTo(72, 104);
      c.bezierCurveTo(70, 70, 186, 70, 186, 106);
      c.bezierCurveTo(186, 160, 150, 214, 126, 238);
      c.bezierCurveTo(100, 212, 70, 160, 72, 104);
      c.closePath();
    }, IC.root);
    line(ctx, [[98, 128], [126, 136]], IC.rootLo, 11);
    line(ctx, [[128, 168], [150, 162]], IC.rootLo, 11);
  },
  souls(ctx) {                          // a little ghost
    ink(ctx, c => {
      c.moveTo(52, 216);
      c.bezierCurveTo(40, 20, 216, 20, 204, 216);
      c.lineTo(172, 188);
      c.lineTo(146, 220);
      c.lineTo(118, 188);
      c.lineTo(88, 220);
      c.closePath();
    }, IC.soul);
    ink(ctx, ellipse(100, 112, 13, 20), INK, 0);
    ink(ctx, ellipse(156, 112, 13, 20), INK, 0);
    line(ctx, [[76, 84], [92, 60]], IC.soulHi, 10);
  },
  demonsilk(ctx) {                      // a bolt of purple cloth
    ink(ctx, rrect(40, 70, 176, 128, 30), IC.silk);
    line(ctx, [[64, 108], [192, 108]], IC.silkHi, 13);
    line(ctx, [[64, 162], [192, 162]], IC.silkLo, 13);
    ink(ctx, poly([[150, 160], [226, 150], [214, 232], [162, 222]]), IC.silkHi);
  },
  soulwine(ctx) {                       // a goblet
    ink(ctx, rrect(84, 206, 88, 26, 10), IC.gold);
    ink(ctx, rrect(116, 150, 24, 62, 6), IC.gold);
    ink(ctx, c => {
      c.moveTo(54, 36);
      c.lineTo(202, 36);
      c.bezierCurveTo(206, 130, 172, 162, 128, 162);
      c.bezierCurveTo(84, 162, 50, 130, 54, 36);
      c.closePath();
    }, IC.gold);
    ink(ctx, ellipse(128, 44, 62, 20), IC.wine, 10);
    line(ctx, [[96, 40], [126, 36]], IC.wineHi, 8);
  },
  ectoplasm(ctx) {                      // a slime blob with a drip
    ink(ctx, c => {
      c.moveTo(40, 150);
      c.bezierCurveTo(30, 40, 226, 40, 216, 150);
      c.bezierCurveTo(214, 186, 188, 190, 180, 170);
      c.bezierCurveTo(176, 226, 138, 232, 136, 180);
      c.bezierCurveTo(124, 204, 96, 204, 92, 176);
      c.bezierCurveTo(74, 196, 42, 188, 40, 150);
      c.closePath();
    }, IC.ecto);
    ink(ctx, circle(102, 106, 20), IC.ectoHi, 0);
    ink(ctx, circle(160, 128, 11), IC.ectoHi, 0);
    line(ctx, [[176, 78], [190, 96]], IC.ectoLo, 10);
  },
  any(ctx) {                            // wildcard: one disc, three resources
    const cols = [IC.wood, IC.root, IC.soul];
    cols.forEach((col, i) => {
      const a0 = -Math.PI / 2 + (i * Math.PI * 2) / 3;
      ink(ctx, c => { c.moveTo(128, 128); c.arc(128, 128, 96, a0, a0 + (Math.PI * 2) / 3); c.closePath(); }, col, 10);
    });
    ink(ctx, circle(128, 128, 96), null);
    ink(ctx, circle(128, 128, 22), IC.bone, 10);
  },

  // ---------- scoring ----------
  strength(ctx) {                       // a citadel tower with a lit doorway
    ink(ctx, poly([[66, 232], [78, 104], [178, 104], [190, 232]]), IC.stone);
    ink(ctx, poly([[52, 112], [52, 36], [88, 36], [88, 62], [110, 62], [110, 36], [146, 36], [146, 62], [168, 62], [168, 36], [204, 36], [204, 112]]), IC.stoneHi);
    ink(ctx, c => {
      c.moveTo(102, 232);
      c.lineTo(102, 176);
      c.bezierCurveTo(102, 136, 154, 136, 154, 176);
      c.lineTo(154, 232);
      c.closePath();
    }, IC.ember, 10);
    line(ctx, [[84, 150], [84, 200]], IC.stoneLo, 10);
  },
  wealth(ctx) {                         // three stacked coins
    [[128, 190], [128, 142], [128, 94]].forEach(([x, y], i) => {
      ink(ctx, c => {
        c.moveTo(x - 78, y);
        c.lineTo(x - 78, y + 26);
        c.bezierCurveTo(x - 78, y + 62, x + 78, y + 62, x + 78, y + 26);
        c.lineTo(x + 78, y);
        c.closePath();
      }, IC.goldLo);
      ink(ctx, ellipse(x, y, 78, 34), i === 2 ? IC.goldHi : IC.gold);
    });
    ink(ctx, ellipse(128, 94, 38, 14), IC.gold, 8);
  },
  infamy(ctx) {                         // a horned skull
    ink(ctx, poly([[66, 96], [24, 30], [92, 62]]), IC.ember);
    ink(ctx, poly([[190, 96], [232, 30], [164, 62]]), IC.ember);
    ink(ctx, c => {
      c.moveTo(48, 134);
      c.bezierCurveTo(44, 30, 212, 30, 208, 134);
      c.bezierCurveTo(208, 166, 190, 178, 178, 184);
      c.lineTo(178, 226);
      c.lineTo(78, 226);
      c.lineTo(78, 184);
      c.bezierCurveTo(66, 178, 48, 166, 48, 134);
      c.closePath();
    }, IC.bone);
    ink(ctx, ellipse(96, 128, 21, 25), INK, 0);
    ink(ctx, ellipse(160, 128, 21, 25), INK, 0);
    ink(ctx, poly([[128, 152], [116, 176], [140, 176]]), INK, 0);
    line(ctx, [[110, 198], [110, 226]], INK, 9);
    line(ctx, [[146, 198], [146, 226]], INK, 9);
  },

  // ---------- board ----------
  tile(ctx) {                           // one territory
    ink(ctx, rrect(36, 36, 184, 184, 36), IC.tile);
    line(ctx, [[72, 84], [118, 120], [104, 170]], IC.tileLo, 13);
    line(ctx, [[118, 120], [176, 108]], IC.tileLo, 13);
  },
  domain(ctx) {                         // three joined territories
    ink(ctx, rrect(22, 22, 104, 104, 22), IC.tileHi);
    ink(ctx, rrect(22, 130, 104, 104, 22), IC.tile);
    ink(ctx, rrect(130, 130, 104, 104, 22), IC.tile);
    line(ctx, [[74, 112], [74, 144]], IC.goldHi, 16);
    line(ctx, [[112, 182], [144, 182]], IC.goldHi, 16);
  },

  // ---------- pacts ----------
  pact(ctx) {                           // a sealed parchment
    ink(ctx, rrect(52, 34, 152, 188, 16), IC.paper);
    line(ctx, [[82, 78], [174, 78]], IC.paperLo, 12);
    line(ctx, [[82, 112], [174, 112]], IC.paperLo, 12);
    line(ctx, [[82, 146], [136, 146]], IC.paperLo, 12);
    ink(ctx, circle(166, 184, 34), IC.wax);
  },
  treasure(ctx) {                       // a chest
    ink(ctx, rrect(34, 110, 188, 116, 14), IC.chest);
    ink(ctx, c => {
      c.moveTo(34, 118);
      c.bezierCurveTo(34, 22, 222, 22, 222, 118);
      c.closePath();
    }, IC.chestLo);
    line(ctx, [[34, 118], [222, 118]], IC.gold, 16);
    line(ctx, [[34, 118], [222, 118]], INK, 4);
    ink(ctx, rrect(106, 98, 44, 52, 10), IC.gold);
    ink(ctx, circle(128, 122, 8), INK, 0);
  },
};

// ---------- sound: a speaker plus separate layers, so the game can show and
// animate each wave on its own. All five share one frame: stacked, they line up.
const SPK = { cx: 118, cy: 128 };
function arc(ctx, r, color, w = 24, a = 0.95) {
  [[INK, w + OUT * 2], [color, w]].forEach(([c, lw]) => {
    ctx.beginPath();
    ctx.arc(SPK.cx, SPK.cy, r, -a, a);
    ctx.lineCap = 'round';
    ctx.lineWidth = lw;
    ctx.strokeStyle = c;
    ctx.stroke();
  });
}
Object.assign(ICONS, {
  speaker(ctx) {
    ink(ctx, rrect(22, 92, 52, 72, 10), IC.stone);
    ink(ctx, poly([[66, 98], [124, 46], [124, 210], [66, 158]]), IC.stoneHi);
    line(ctx, [[108, 80], [108, 176]], IC.stoneLo, 10);
  },
  speaker_wave1(ctx) { arc(ctx, 42, IC.bone); },
  speaker_wave2(ctx) { arc(ctx, 78, IC.bone); },
  speaker_wave3(ctx) { arc(ctx, 114, IC.bone); },
  speaker_mute(ctx) {
    line(ctx, [[160, 92], [228, 164]], INK, 26 + OUT * 2);
    line(ctx, [[228, 92], [160, 164]], INK, 26 + OUT * 2);
    line(ctx, [[160, 92], [228, 164]], IC.wax, 26);
    line(ctx, [[228, 92], [160, 164]], IC.wax, 26);
  },
});

// ---------- chrome ----------
Object.assign(ICONS, {
  menu(ctx) {                           // three bars: the in-game menu
    [64, 128, 192].forEach(y => ink(ctx, rrect(34, y - 21, 188, 42, 21), IC.bone));
  },
});

// ---------- treasures: one item per value (+1 .. +6), rarer = worth more ----------
function tooth(ctx, x, y, s, rot) {      // a molar: big rounded crown, two short roots
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(rot);
  ctx.scale(s, s);
  ink(ctx, c => {
    c.moveTo(-40, -22);
    c.bezierCurveTo(-42, -50, -14, -50, 0, -40);
    c.bezierCurveTo(14, -50, 42, -50, 40, -22);
    c.bezierCurveTo(40, 0, 34, 14, 28, 18);
    c.bezierCurveTo(24, 34, 18, 40, 12, 40);
    c.bezierCurveTo(6, 40, 6, 24, 0, 22);
    c.bezierCurveTo(-6, 24, -6, 40, -12, 40);
    c.bezierCurveTo(-18, 40, -24, 34, -28, 18);
    c.bezierCurveTo(-34, 14, -40, 0, -40, -22);
    c.closePath();
  }, IC.gold, OUT / s);
  line(ctx, [[-24, -28], [-8, -34]], IC.goldHi, 8 / s);
  ctx.restore();
}
Object.assign(ICONS, {
  gold_teeth(ctx) {                     // +1: a little pile of gold teeth
    tooth(ctx, 82, 156, 1.05, -0.35);
    tooth(ctx, 176, 160, 1.05, 0.3);
    tooth(ctx, 128, 104, 1.2, 0.05);
  },
  spare_ribs(ctx) {                     // +2: a little rack of ribs off a spine, with a bow
    [[INK, 24 + OUT * 2], [IC.bone, 24]].forEach(([col, w]) => {
      [70, 120, 170].forEach(y => {                                     // ribs, curving down and out
        ctx.beginPath();
        ctx.moveTo(72, y);
        ctx.bezierCurveTo(140, y - 30, 206, y - 4, 214, y + 34);
        ctx.lineCap = 'round';
        ctx.lineWidth = w;
        ctx.strokeStyle = col;
        ctx.stroke();
      });
    });
    ink(ctx, rrect(46, 40, 40, 184, 18), IC.boneLo);                   // the spine
    line(ctx, [[54, 92], [78, 92]], INK, 6);
    line(ctx, [[54, 144], [78, 144]], INK, 6);
    ink(ctx, poly([[66, 40], [24, 14], [28, 62]]), IC.wax);            // bow on top
    ink(ctx, poly([[66, 40], [108, 14], [104, 62]]), IC.wax);
    ink(ctx, circle(66, 40, 13), IC.wax);
  },
  charons_coin(ctx) {                   // +3: the ferryman's coin, a skull struck on it
    ink(ctx, circle(128, 128, 100), IC.goldLo);
    ink(ctx, circle(128, 120, 92), IC.gold);
    ink(ctx, circle(128, 120, 70), null, 8);
    ink(ctx, c => {                     // skull
      c.moveTo(94, 116);
      c.bezierCurveTo(90, 66, 166, 66, 162, 116);
      c.bezierCurveTo(162, 132, 154, 138, 148, 142);
      c.lineTo(148, 160);
      c.lineTo(108, 160);
      c.lineTo(108, 142);
      c.bezierCurveTo(102, 138, 94, 132, 94, 116);
      c.closePath();
    }, IC.goldHi, 9);
    ink(ctx, ellipse(113, 112, 10, 12), INK, 0);
    ink(ctx, ellipse(143, 112, 10, 12), INK, 0);
    line(ctx, [[64, 60], [84, 46]], IC.goldHi, 10);
  },
  sin_tax(ctx) {                        // +4: a sack of collected tax, stamped with horns
    ink(ctx, c => {
      c.moveTo(98, 70);
      c.bezierCurveTo(30, 110, 26, 226, 128, 228);
      c.bezierCurveTo(230, 226, 226, 110, 158, 70);
      c.closePath();
    }, IC.chest);
    ink(ctx, poly([[96, 74], [80, 36], [128, 56], [176, 36], [160, 74]]), IC.chestLo);   // tied neck
    line(ctx, [[94, 74], [162, 74]], IC.gold, 12);
    ink(ctx, circle(128, 156, 40), IC.wax);                                              // the stamp
    ink(ctx, poly([[106, 146], [96, 118], [118, 136]]), IC.bone, 6);                     // horns on it
    ink(ctx, poly([[150, 146], [160, 118], [138, 136]]), IC.bone, 6);
    ink(ctx, circle(128, 162, 14), IC.bone, 6);
  },
  bone_china(ctx) {                     // +5: a dainty teacup made of bone
    ink(ctx, ellipse(128, 206, 102, 26), IC.boneLo);                                     // saucer
    [[INK, 16 + OUT * 2], [IC.bone, 16]].forEach(([col, w]) => {                        // handle
      ctx.beginPath();
      ctx.arc(194, 134, 28, -1.3, 1.5);
      ctx.lineCap = 'round';
      ctx.lineWidth = w;
      ctx.strokeStyle = col;
      ctx.stroke();
    });
    ink(ctx, c => {                                                                      // cup
      c.moveTo(48, 92);
      c.lineTo(208, 92);
      c.bezierCurveTo(206, 172, 176, 204, 128, 204);
      c.bezierCurveTo(80, 204, 50, 172, 48, 92);
      c.closePath();
    }, IC.bone);
    ink(ctx, ellipse(128, 94, 80, 18), IC.wine, 10);                                     // the tea
    line(ctx, [[72, 130], [184, 130]], IC.wax, 9);                                       // red band
    ink(ctx, circle(128, 160, 11), INK, 0);                                              // a tiny skull mark
  },
  precious_bane(ctx) {                  // +6: Hell's own gold - a glowing, cursed nugget
    ink(ctx, poly([[56, 150], [70, 92], [116, 56], [176, 66], [214, 112], [204, 176], [150, 214], [86, 204]]), IC.gold);
    ink(ctx, poly([[90, 112], [120, 84], [166, 92], [150, 126], [106, 136]]), IC.goldHi, 0);
    line(ctx, [[98, 176], [132, 154], [150, 184], [182, 160]], IC.ember, 11);           // the curse glowing through
    line(ctx, [[98, 176], [132, 154], [150, 184]], IC.emberHi, 4);
    [[206, 54, 16], [48, 72, 11], [214, 206, 10]].forEach(([x, y, r]) => {              // sparkles
      line(ctx, [[x - r, y], [x + r, y]], IC.goldHi, 7);
      line(ctx, [[x, y - r], [x, y + r]], IC.goldHi, 7);
    });
  },
});

// ---------- take-that ----------
Object.assign(ICONS, {
  blight(ctx) {                         // a cracked, darkened tile with a wilted sprout
    ink(ctx, rrect(28, 96, 200, 132, 26), '#4A2A4E');
    line(ctx, [[60, 196], [98, 170], [92, 140]], '#2A1630', 11);
    line(ctx, [[98, 170], [150, 182], [196, 156]], '#2A1630', 11);
    ink(ctx, circle(178, 202, 12), '#9BB04A', 0);
    ink(ctx, circle(70, 126, 9), '#9BB04A', 0);
    // a stem that rises, bends over and hangs its head, with a limp leaf
    const stem = c => { c.moveTo(124, 152); c.bezierCurveTo(118, 70, 150, 28, 180, 44); c.bezierCurveTo(200, 56, 200, 84, 194, 100); };
    [[INK, 14 + OUT * 2], ['#7C7A3A', 14]].forEach(([col, w]) => {
      ctx.beginPath(); stem(ctx); ctx.lineCap = 'round'; ctx.lineWidth = w; ctx.strokeStyle = col; ctx.stroke();
    });
    ink(ctx, ellipse(194, 120, 16, 26, 0.15), '#8E8A3E');          // the drooping bud
    ink(ctx, ellipse(96, 104, 30, 13, 0.55), '#6E6A30');            // a limp leaf
  },
});

function renderIcon(name) {
  const c = newCanvas(IS);
  ICONS[name](c.getContext('2d'));
  return c;
}
