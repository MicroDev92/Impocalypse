'use strict';
// The Seven Sins (2026-12-04): pacts become sins, each with its own icon, plus a
// "devil's bargain" contract. PREVIEW ONLY for now - not in ICONS, so the regular
// export is untouched until Aleksa approves. previewSinsSheet() renders the review.
// Same icon rules as icons.js: 256 frame, warm-black outline, flat colours, one
// highlight, readable at 24-32 px.

const SC = {
  envy: '#6DCB52', envyHi: '#B8F59A', envyLo: '#3C8A2E',
  lust: '#E8457E', lustHi: '#FF9CC0', lustLo: '#A82A5A',
  wrath: '#E0443A', wrathHi: '#FF8A6A',
  sloth: '#8FA6C8', slothHi: '#C9D8EE', slothLo: '#5E7398',
  blood: '#B0182E',
};

const SIN_ICONS = {
  greed(ctx) {                          // a clawed hand clutching a gold coin
    ink(ctx, circle(150, 104, 62), IC.gold);
    ink(ctx, circle(150, 104, 36), null, 10);
    line(ctx, [[118, 70], [138, 58]], IC.goldHi, 10);
    // the hand, coming up from below, fingers curled over the coin
    ink(ctx, poly([[46, 242], [64, 150], [110, 132], [150, 170], [112, 242]]), '#9A5A8A');
    [[96, 150, 104, 92, 132, 82], [124, 160, 150, 120, 178, 132], [146, 182, 186, 168, 200, 196]].forEach(f => {
      ink(ctx, c => { c.moveTo(f[0] - 14, f[1]); c.quadraticCurveTo(f[2], f[3], f[4], f[5]); c.lineTo(f[4] + 10, f[5] + 22); c.quadraticCurveTo(f[2] + 8, f[3] + 26, f[0] + 10, f[1] + 10); c.closePath(); }, '#9A5A8A', 12);
      ink(ctx, poly([[f[4] - 2, f[5] - 6], [f[4] + 20, f[5] + 4], [f[4] + 6, f[5] + 16]]), IC.bone, 8);   // claw
    });
  },
  gluttony(ctx) {                       // a gaping maw, teeth and tongue
    ink(ctx, ellipse(128, 132, 104, 92), SC.blood);
    ink(ctx, ellipse(128, 150, 66, 48), '#3A0E14', 0);
    ink(ctx, ellipse(128, 178, 44, 22), SC.lust, 10);                       // tongue
    for (let i = 0; i < 5; i++) {
      const x = 66 + i * 31;
      ink(ctx, poly([[x - 13, 92], [x + 13, 92], [x, 124]]), IC.bone, 8);    // top teeth
    }
    for (let i = 0; i < 4; i++) {
      const x = 82 + i * 31;
      ink(ctx, poly([[x - 12, 206], [x + 12, 206], [x, 180]]), IC.bone, 8);  // bottom teeth
    }
    line(ctx, [[60, 96], [96, 68]], '#E04A5C', 10);
  },
  pride(ctx) {                          // a horned crown
    ink(ctx, poly([[40, 196], [40, 96], [86, 140], [128, 70], [170, 140], [216, 96], [216, 196]]), IC.gold);
    ink(ctx, rrect(36, 186, 184, 40, 12), IC.goldLo);
    ink(ctx, c => { c.moveTo(52, 104); c.quadraticCurveTo(20, 60, 44, 24); c.quadraticCurveTo(52, 70, 74, 92); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(204, 104); c.quadraticCurveTo(236, 60, 212, 24); c.quadraticCurveTo(204, 70, 182, 92); c.closePath(); }, IC.bone, 10);
    ink(ctx, circle(128, 150, 20), SC.blood, 10);
    line(ctx, [[60, 176], [100, 176]], IC.goldHi, 9);
  },
  sloth(ctx) {                          // a heavy-lidded eye, nodding off
    ink(ctx, c => { c.moveTo(28, 140); c.quadraticCurveTo(128, 50, 228, 140); c.quadraticCurveTo(128, 214, 28, 140); c.closePath(); }, IC.bone);
    ink(ctx, circle(128, 150, 40), SC.sloth, 10);
    ink(ctx, circle(128, 154, 16), INK, 0);
    // the lid drooping over the top half
    ink(ctx, c => { c.moveTo(28, 140); c.quadraticCurveTo(128, 50, 228, 140); c.quadraticCurveTo(128, 124, 28, 140); c.closePath(); }, SC.slothLo);
    line(ctx, [[40, 138], [128, 128], [216, 138]], INK, 10);
    // z z
    [[176, 40, 28], [212, 18, 20]].forEach(([x, y, s]) => line(ctx, [[x, y], [x + s, y], [x, y + s], [x + s, y + s]], SC.slothHi, 10));
  },
  wrath(ctx) {                          // a clenched fist wreathed in flame
    ink(ctx, c => {
      c.moveTo(60, 230); c.bezierCurveTo(20, 170, 60, 120, 54, 70);
      c.bezierCurveTo(90, 100, 96, 60, 128, 20); c.bezierCurveTo(150, 70, 170, 60, 200, 74);
      c.bezierCurveTo(196, 130, 236, 170, 196, 230); c.closePath();
    }, IC.ember);
    ink(ctx, rrect(70, 104, 116, 110, 30), SC.wrath);
    for (let i = 0; i < 4; i++) line(ctx, [[86 + i * 28, 112], [86 + i * 28, 150]], '#9E2A24', 10);
    ink(ctx, rrect(56, 150, 60, 44, 20), SC.wrath, 12);                        // thumb
    line(ctx, [[84, 120], [170, 120]], SC.wrathHi, 8);
  },
  envy(ctx) {                           // a green eye with a slit pupil
    ink(ctx, c => { c.moveTo(20, 128); c.quadraticCurveTo(128, 20, 236, 128); c.quadraticCurveTo(128, 236, 20, 128); c.closePath(); }, IC.bone);
    ink(ctx, circle(128, 128, 58), SC.envy, 12);
    ink(ctx, ellipse(128, 128, 14, 46), INK, 0);
    ink(ctx, circle(104, 104, 12), SC.envyHi, 0);
    line(ctx, [[48, 92], [36, 70]], INK, 9);
    line(ctx, [[208, 92], [220, 70]], INK, 9);
  },
  lust(ctx) {                           // a heart with little horns and a devil tail
    ink(ctx, c => { c.moveTo(150, 210); c.bezierCurveTo(230, 190, 250, 240, 236, 250); }, null, 12);
    line(ctx, [[150, 214], [196, 222], [232, 244]], SC.lustLo, 10);
    ink(ctx, poly([[222, 228], [250, 236], [230, 256]]), SC.lustLo, 8);
    ink(ctx, c => { c.moveTo(78, 62); c.quadraticCurveTo(58, 28, 70, 10); c.quadraticCurveTo(88, 34, 98, 54); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(178, 62); c.quadraticCurveTo(198, 28, 186, 10); c.quadraticCurveTo(168, 34, 158, 54); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => {
      c.moveTo(128, 224); c.bezierCurveTo(20, 160, 20, 54, 84, 50);
      c.bezierCurveTo(108, 48, 122, 62, 128, 80); c.bezierCurveTo(134, 62, 148, 48, 172, 50);
      c.bezierCurveTo(236, 54, 236, 160, 128, 224); c.closePath();
    }, SC.lust);
    ink(ctx, ellipse(86, 96, 18, 12, -0.6), SC.lustHi, 0);
  },
  bargain(ctx) {                        // a contract signed in blood, quill and horned seal
    ink(ctx, rrect(46, 30, 140, 196, 18), IC.paper);
    line(ctx, [[72, 72], [160, 72]], IC.paperLo, 10);
    line(ctx, [[72, 104], [160, 104]], IC.paperLo, 10);
    line(ctx, [[72, 136], [130, 136]], IC.paperLo, 10);
    line(ctx, [[70, 180], [92, 168], [112, 184], [134, 170]], SC.blood, 9);   // the signature
    ink(ctx, circle(176, 196, 34), SC.blood);
    ink(ctx, poly([[160, 186], [166, 168], [172, 186]]), IC.bone, 6);
    ink(ctx, poly([[180, 186], [186, 168], [192, 186]]), IC.bone, 6);
    // quill
    ink(ctx, c => { c.moveTo(214, 20); c.quadraticCurveTo(250, 60, 196, 120); c.lineTo(186, 112); c.quadraticCurveTo(196, 60, 214, 20); c.closePath(); }, '#2E2A36', 10);
    line(ctx, [[192, 116], [168, 150]], INK, 8);
    ink(ctx, circle(166, 156, 7), SC.blood, 0);
  },
};

function renderSin(name) {
  const c = newCanvas(256);
  SIN_ICONS[name](c.getContext('2d'));
  return thickenOutline(c, 6);
}

async function previewSinsSheet() {
  const names = ['greed', 'gluttony', 'pride', 'sloth', 'wrath', 'envy', 'lust', 'bargain'];
  const labels = ['Greed', 'Gluttony', 'Pride', 'Sloth', 'Wrath', 'Envy', 'Lust', "Devil's bargain"];
  const W = 2000, H = 1640;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310';
  g.fillRect(0, 0, W, H);
  const font = px => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => { g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y); };

  text('THE SEVEN SINS + THE BARGAIN', 60, 70, 40, '#F07A2A');
  names.forEach((n, i) => {
    const x = 60 + i * 240;
    g.drawImage(mipDown(renderSin(n), 200), x, 100);
    text(labels[i], x + 100, 340, 26, '#F5E8D2', 'center');
    // in-game sizes: 48, 32, 24 px on a sidebar-coloured chip
    g.fillStyle = '#2A1C17';
    g.fillRect(x + 10, 370, 180, 64);
    [[48, 18], [32, 82], [24, 132]].forEach(([s, dx]) => g.drawImage(mipDown(renderSin(n), s), x + 10 + dx, 370 + (64 - s) / 2));
  });
  text('in-game sizes: 48 / 32 / 24 px', 60, 470, 22, '#D8B79B');

  // Card mock-ups, two layouts: A = the sin alone, B = the sin on the pact scroll.
  const cardImg = (sin, formula, onScroll) => {
    const c = newCanvas(CARD.w, CARD.h);
    const cg = c.getContext('2d');
    drawCardFrame(cg);
    const box = 268;
    if (onScroll) {
      cg.drawImage(mipDown(renderBuilding('pact'), box + 30), (CARD.w - box - 30) / 2, 116);
      cg.drawImage(mipDown(renderSin(sin), 170), (CARD.w - 170) / 2 + 6, 180);
    } else {
      cg.drawImage(mipDown(renderSin(sin), box), (CARD.w - box) / 2, 130);
    }
    cg.fillStyle = '#3A2418';
    cg.textBaseline = 'alphabetic';
    let x = (CARD.w - formula.width) / 2;
    for (const part of formula.parts) {
      if (part.icon) { cg.drawImage(mipDown(thickenOutline(renderIcon(part.icon), 6), part.size || 110), x, 600 - (part.size || 110) + 14); x += (part.size || 110) + 6; }
      else { cg.font = font(part.px || 96); cg.textAlign = 'left'; cg.fillText(part.t, x, 600); x += cg.measureText(part.t).width + 6; }
    }
    return c;
  };
  const measure = parts => {
    let w = 0;
    for (const p of parts) {
      if (p.icon) w += (p.size || 110) + 6;
      else { g.font = font(p.px || 96); w += g.measureText(p.t).width + 6; }
    }
    return { parts, width: w };
  };
  const mocks = [
    ['Greed: +3 per resource kind', 'greed', measure([{ t: '+3' }, { t: '/', px: 64 }, { icon: 'any' }])],
    ['Gluttony: +1 per tile, biggest', 'gluttony', measure([{ t: '+1' }, { t: '/', px: 64 }, { icon: 'tile' }])],
    ['Pride: +4 per Str 3 citadel', 'pride', measure([{ t: '+4' }, { t: '/', px: 64 }, { icon: 'strength' }])],
    ['Wrath: +3 per tile blighted', 'wrath', measure([{ t: '+3' }, { t: '/', px: 64 }, { icon: 'blight' }])],
    ['Insatiable: 25+ tiles = 12', 'gluttony', measure([{ t: '25', px: 72 }, { icon: 'tile', size: 80 }, { t: '=12', px: 72 }])],
    ['Blood Contract: +18, -3 per', 'bargain', measure([{ t: '+18', px: 80 }, { t: '-3', px: 64 }, { icon: 'domain', size: 80 }])],
  ];
  text('CARD LAYOUT A: THE SIN ALONE', 60, 540, 30, '#D8B79B');
  text('CARD LAYOUT B: THE SIN ON THE PACT SCROLL', 1040, 540, 30, '#D8B79B');
  mocks.forEach(([label, sin, f], i) => {
    const s = 0.34;
    const col = i % 3, row = Math.floor(i / 3);
    const xa = 60 + col * 310, xb = 1040 + col * 310, y = 570 + row * 520;
    g.drawImage(cardImg(sin, f, false), xa, y, CARD.w * s * 1.4, CARD.h * s * 1.4);
    g.drawImage(cardImg(sin, f, true), xb, y, CARD.w * s * 1.4, CARD.h * s * 1.4);
    text(label, xa + 124, y + 390, 18, '#F5E8D2', 'center');
    text(label, xb + 124, y + 390, 18, '#F5E8D2', 'center');
  });

  await saveCanvas(sheet, '_sins_sheet.png');
  document.title = 'SINS DONE';
}

// ---- v2 redraws (2026-12-04): Greed was a muddle at 24 px, Wrath read as a box ----
function finger(ctx, pts, w, fill) {
  for (const [lw, col] of [[w + 2 * OUT, INK], [w, fill]]) {
    smoothOpen(ctx, pts);
    ctx.lineCap = 'round'; ctx.lineJoin = 'round';
    ctx.lineWidth = lw; ctx.strokeStyle = col; ctx.stroke();
  }
}
Object.assign(SIN_ICONS, {
  greed(ctx) {                          // a big gold coin; clawed fingers hook its bottom edge
    ink(ctx, circle(128, 102, 90), IC.gold);
    ink(ctx, circle(128, 102, 62), IC.goldLo, 10);
    ink(ctx, poly([[104, 84], [112, 52], [120, 84]]), IC.goldHi, 8);        // a horned stamp
    ink(ctx, poly([[136, 84], [144, 52], [152, 84]]), IC.goldHi, 8);
    ink(ctx, rrect(100, 84, 56, 46, 16), IC.goldHi, 8);
    line(ctx, [[64, 56], [86, 36]], IC.goldHi, 12);
    const skin = '#8E4FA0';
    ink(ctx, ellipse(128, 248, 96, 34), skin);                              // the hand, below the coin
    [[82, 244, 80, 214, 88, 184], [118, 240, 116, 210, 120, 178], [154, 240, 156, 210, 150, 178], [190, 244, 194, 214, 184, 184]]
      .forEach(([x0, y0, x1, y1, x2, y2]) => {
        finger(ctx, [[x0, y0], [x1, y1], [x2, y2]], 20, skin);
        ink(ctx, poly([[x2 - 11, y2 + 2], [x2 + 11, y2 + 2], [x2, y2 - 22]]), IC.bone, 8);   // claw digging into the rim
      });
  },
  wrath(ctx) {                          // a horned skull, scowling, in flames
    ink(ctx, c => {
      c.moveTo(40, 240); c.bezierCurveTo(4, 170, 40, 120, 30, 60);
      c.bezierCurveTo(70, 90, 80, 50, 104, 14); c.bezierCurveTo(118, 50, 138, 50, 152, 14);
      c.bezierCurveTo(176, 50, 186, 90, 226, 60); c.bezierCurveTo(216, 120, 252, 170, 216, 240); c.closePath();
    }, IC.ember);
    ink(ctx, c => { c.moveTo(74, 96); c.quadraticCurveTo(40, 60, 54, 26); c.quadraticCurveTo(70, 66, 96, 84); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(182, 96); c.quadraticCurveTo(216, 60, 202, 26); c.quadraticCurveTo(186, 66, 160, 84); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => {                                                          // skull
      c.moveTo(60, 140); c.bezierCurveTo(60, 70, 196, 70, 196, 140);
      c.bezierCurveTo(196, 176, 180, 186, 172, 196); c.lineTo(172, 228); c.lineTo(84, 228); c.lineTo(84, 196);
      c.bezierCurveTo(76, 186, 60, 176, 60, 140); c.closePath();
    }, IC.bone);
    ink(ctx, poly([[78, 128], [120, 146], [112, 168], [84, 160]]), SC.blood, 10);     // scowling eyes
    ink(ctx, poly([[178, 128], [136, 146], [144, 168], [172, 160]]), SC.blood, 10);
    line(ctx, [[74, 118], [122, 138]], INK, 12);                                      // brows
    line(ctx, [[182, 118], [134, 138]], INK, 12);
    ink(ctx, poly([[120, 176], [136, 176], [128, 192]]), INK, 0);                     // nose
    line(ctx, [[96, 210], [160, 210]], INK, 8);                                       // gritted teeth
    [108, 128, 148].forEach(x => line(ctx, [[x, 198], [x, 222]], INK, 7));
  },
});

async function previewSinsV2() {
  const W = 1500, H = 900;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310'; g.fillRect(0, 0, W, H);
  const font = px => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => { g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y); };
  text('GREED AND WRATH, REDRAWN', 60, 70, 40, '#F07A2A');
  ['greed', 'wrath'].forEach((n, i) => {
    const x = 60 + i * 720;
    g.drawImage(mipDown(renderSin(n), 260), x, 100);
    text(n === 'greed' ? 'Greed' : 'Wrath', x + 130, 400, 30, '#F5E8D2', 'center');
    g.fillStyle = '#2A1C17'; g.fillRect(x + 290, 160, 200, 70);
    [[48, 10], [32, 80], [24, 136]].forEach(([s, dx]) => g.drawImage(mipDown(renderSin(n), s), x + 290 + dx, 160 + (70 - s) / 2));
    text('48 / 32 / 24 px', x + 390, 260, 20, '#D8B79B', 'center');
    // card, layout A
    const c = newCanvas(CARD.w, CARD.h); const cg = c.getContext('2d');
    drawCardFrame(cg);
    cg.drawImage(mipDown(renderSin(n), 268), (CARD.w - 268) / 2, 130);
    cg.fillStyle = '#3A2418'; cg.font = font(96); cg.textAlign = 'left';
    const plus = '+3'; const wp = cg.measureText(plus).width; cg.font = font(64); const ws = cg.measureText('/').width;
    let cx = (CARD.w - (wp + ws + 122)) / 2;
    cg.font = font(96); cg.fillText(plus, cx, 600); cx += wp + 4;
    cg.font = font(64); cg.fillText('/', cx, 590); cx += ws + 6;
    cg.drawImage(mipDown(thickenOutline(renderIcon(n === 'greed' ? 'any' : 'blight'), 6), 110), cx, 504);
    g.drawImage(c, x + 290, 300, CARD.w * 0.75, CARD.h * 0.75);
  });
  await saveCanvas(sheet, '_sins_v2.png');
  document.title = 'V2 DONE';
}

// ---- Medallions (2026-12-04): one shared seal so all pacts read as a family ----
const MED = { disc: '#5E1220', discHi: '#7E1C2C', rim: '#F2B53C', rimLo: '#B9781F' };

function renderMedallion(name) {
  const c = newCanvas(256);
  const ctx = c.getContext('2d');
  ink(ctx, circle(128, 128, 116), MED.rim, OUT);                  // gold rim
  ink(ctx, circle(128, 128, 98), MED.disc, 8);                    // wax-dark disc
  ctx.save();
  ctx.beginPath(); circle(128, 128, 92)(ctx); ctx.clip();
  fillEllipse(ctx, 98, 86, 70, 46, MED.discHi, -0.5);             // one soft highlight
  ctx.restore();
  // the sin, scaled into the disc
  const sin = newCanvas(256);
  SIN_ICONS[name](sin.getContext('2d'));
  ctx.drawImage(thickenOutline(sin, 6), 128 - 86, 128 - 86, 172, 172);
  // a small notch at the top, like a seal's tab
  ink(ctx, poly([[112, 10], [128, 30], [144, 10]]), MED.rim, 8);
  return thickenOutline(c, 6);
}

async function previewMedallions() {
  const names = ['greed', 'gluttony', 'pride', 'sloth', 'wrath', 'envy', 'lust', 'bargain'];
  const labels = ['Greed', 'Gluttony', 'Pride', 'Sloth', 'Wrath', 'Envy', 'Lust', 'Bargain'];
  const W = 2000, H = 1500;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310'; g.fillRect(0, 0, W, H);
  const font = px => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => { g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y); };

  text('SINS IN ONE SHARED MEDALLION', 60, 70, 40, '#F07A2A');
  names.forEach((n, i) => {
    const x = 60 + i * 240;
    g.drawImage(mipDown(renderMedallion(n), 200), x, 100);
    text(labels[i], x + 100, 340, 26, '#F5E8D2', 'center');
    g.fillStyle = '#2A1C17'; g.fillRect(x + 10, 370, 180, 64);
    [[48, 18], [32, 82], [24, 132]].forEach(([s, dx]) => g.drawImage(mipDown(renderMedallion(n), s), x + 10 + dx, 370 + (64 - s) / 2));
  });
  text('in-game sizes: 48 / 32 / 24 px', 60, 470, 22, '#D8B79B');

  // ---- card faces
  const formulaOn = (cg, lead, icon) => {
    cg.fillStyle = '#3A2418'; cg.textAlign = 'left';
    cg.font = font(96); const wp = cg.measureText(lead).width;
    cg.font = font(64); const ws = icon ? cg.measureText('/').width : 0;
    let cx = (CARD.w - (wp + (icon ? ws + 122 : 0))) / 2;
    cg.font = font(96); cg.fillText(lead, cx, 600); cx += wp + 4;
    if (icon) { cg.font = font(64); cg.fillText('/', cx, 590); cx += ws + 6; cg.drawImage(mipDown(thickenOutline(renderIcon(icon), 6), 110), cx, 504); }
  };
  const seal = cg => {                                   // small wax seal in the top-left corner
    ink(cg, circle(98, 104, 40), '#B0182E', 12);
    ink(cg, poly([[82, 96], [88, 72], [94, 96]]), IC.bone, 6);
    ink(cg, poly([[102, 96], [108, 72], [114, 96]]), IC.bone, 6);
  };
  const darken = cg => {                                 // reddish parchment for pacts
    cg.save();
    cg.beginPath(); rrect(52, 52, CARD.w - 104, CARD.h - 104, 26)(cg); cg.clip();
    cg.globalCompositeOperation = 'multiply';
    cg.fillStyle = '#D98C7A';
    cg.fillRect(0, 0, CARD.w, CARD.h);
    cg.restore();
  };
  const card = (art, lead, icon, mode) => {
    const c = newCanvas(CARD.w, CARD.h); const cg = c.getContext('2d');
    drawCardFrame(cg);
    if (mode === 'dark') darken(cg);
    cg.drawImage(mipDown(art, 268), (CARD.w - 268) / 2, 130);
    if (mode === 'seal') seal(cg);
    formulaOn(cg, lead, icon);
    return c;
  };
  const pacts = [['greed', '+3', 'any'], ['envy', '+1', 'tile'], ['wrath', '+3', 'blight'], ['lust', '+5', 'domain']];
  const others = [
    card(renderBuilding('altar'), '+', 'heartbeets', null),
    card(mipDown(thickenOutline(renderIcon('charons_coin'), 6), 256), '+3', null, null),
    card(renderBuilding('citadel2'), 'Str 2', null, null),
  ];
  const rows = [
    ['A: MEDALLION ONLY', null],
    ['B: MEDALLION + REDDISH PARCHMENT', 'dark'],
    ['C: MEDALLION + WAX SEAL IN THE CORNER', 'seal'],
  ];
  const s = 0.32;
  rows.forEach(([label, mode], r) => {
    const y = 530 + r * 320;
    text(label, 60, y + 20, 26, '#D8B79B');
    pacts.forEach(([n, lead, icon], i) => g.drawImage(card(renderMedallion(n), lead, icon, mode), 60 + i * 180, y + 36, CARD.w * s, CARD.h * s));
    text('vs', 60 + 4 * 180 + 20, y + 160, 28, '#D8B79B');
    others.forEach((c, i) => g.drawImage(c, 60 + 4 * 180 + 80 + i * 180, y + 36, CARD.w * s, CARD.h * s));
  });
  text('pacts                                                              altar / treasure / citadel', 60, 1490, 20, '#D8B79B');

  await saveCanvas(sheet, '_sins_medallions.png');
  document.title = 'MED DONE';
}

// ---- v3 (2026-12-04), after a ChatGPT critique: simpler, bigger, distinct ----
Object.assign(SIN_ICONS, {
  greed(ctx) {                          // a clawed hand clutching one big coin
    ink(ctx, circle(140, 104, 82), IC.gold);
    ink(ctx, circle(140, 104, 54), IC.goldLo, 10);
    ink(ctx, poly([[122, 92], [128, 64], [134, 92]]), IC.goldHi, 7);
    ink(ctx, poly([[146, 92], [152, 64], [158, 92]]), IC.goldHi, 7);
    ink(ctx, rrect(118, 90, 44, 36, 14), IC.goldHi, 7);
    const skin = '#8E4FA0';
    ink(ctx, c => { c.moveTo(30, 250); c.bezierCurveTo(20, 200, 50, 160, 96, 160); c.lineTo(200, 170); c.bezierCurveTo(230, 190, 220, 240, 190, 250); c.closePath(); }, skin);
    [[86, 168], [122, 162], [158, 164], [192, 174]].forEach(([x, y]) => {
      finger(ctx, [[x, y + 30], [x - 2, y - 2], [x + 6, y - 30]], 24, skin);
      ink(ctx, poly([[x - 4, y - 30], [x + 18, y - 34], [x + 8, y - 60]]), IC.bone, 8);
    });
    finger(ctx, [[44, 210], [40, 160], [64, 128]], 26, skin);               // thumb
    ink(ctx, poly([[56, 126], [78, 120], [72, 98]]), IC.bone, 8);
  },
  gluttony(ctx) {                       // a big maw: four big teeth, tongue lolling out
    ink(ctx, ellipse(128, 120, 108, 92), SC.blood);
    ink(ctx, ellipse(128, 132, 74, 52), '#2A080E', 0);
    [[84, 84], [114, 82], [144, 82], [174, 84]].forEach(([x, y]) => ink(ctx, poly([[x - 16, y], [x + 16, y], [x, y + 40]]), IC.bone, 9));
    [[100, 182], [156, 182]].forEach(([x, y]) => ink(ctx, poly([[x - 16, y], [x + 16, y], [x, y - 34]]), IC.bone, 9));
    ink(ctx, c => { c.moveTo(104, 160); c.bezierCurveTo(100, 240, 156, 250, 158, 196); c.lineTo(150, 160); c.closePath(); }, '#F27A9A');
    line(ctx, [[128, 170], [132, 222]], '#C24A6E', 8);
  },
  pride(ctx) {                          // the horned crown, bigger
    ctx.save(); ctx.translate(128, 132); ctx.scale(1.12, 1.12); ctx.translate(-128, -132);
    ink(ctx, poly([[40, 196], [40, 96], [86, 140], [128, 70], [170, 140], [216, 96], [216, 196]]), IC.gold);
    ink(ctx, rrect(36, 186, 184, 36, 12), IC.goldLo);
    ink(ctx, c => { c.moveTo(52, 104); c.quadraticCurveTo(22, 64, 44, 30); c.quadraticCurveTo(52, 72, 74, 92); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(204, 104); c.quadraticCurveTo(234, 64, 212, 30); c.quadraticCurveTo(204, 72, 182, 92); c.closePath(); }, IC.bone, 10);
    ink(ctx, circle(128, 152, 22), SC.blood, 10);
    ctx.restore();
  },
  sloth(ctx) {                          // a half-shut eye under a heavy lid, one big Z
    ink(ctx, c => { c.moveTo(24, 160); c.quadraticCurveTo(128, 236, 232, 160); c.closePath(); }, IC.bone);
    ink(ctx, c => { c.moveTo(88, 166); c.arc(128, 166, 40, Math.PI, 0, true); c.closePath(); }, SC.sloth, 10);
    ink(ctx, c => { c.moveTo(24, 160); c.quadraticCurveTo(128, 60, 232, 160); c.quadraticCurveTo(128, 150, 24, 160); c.closePath(); }, SC.slothLo);
    line(ctx, [[36, 160], [128, 154], [220, 160]], INK, 12);
    ink(ctx, poly([[150, 22], [222, 22], [222, 40], [180, 82], [224, 82], [224, 102], [148, 102], [148, 84], [190, 42], [150, 42]]), SC.slothHi, 10);
  },
  wrath(ctx) {                          // horned skull, one calm flame shape behind
    ink(ctx, c => {
      c.moveTo(46, 236); c.bezierCurveTo(10, 170, 44, 110, 70, 60);
      c.bezierCurveTo(88, 92, 100, 70, 128, 14); c.bezierCurveTo(156, 70, 168, 92, 186, 60);
      c.bezierCurveTo(212, 110, 246, 170, 210, 236); c.closePath();
    }, IC.ember);
    ink(ctx, c => { c.moveTo(76, 100); c.quadraticCurveTo(44, 64, 58, 32); c.quadraticCurveTo(72, 70, 98, 86); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(180, 100); c.quadraticCurveTo(212, 64, 198, 32); c.quadraticCurveTo(184, 70, 158, 86); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => {
      c.moveTo(62, 144); c.bezierCurveTo(62, 74, 194, 74, 194, 144);
      c.bezierCurveTo(194, 178, 178, 188, 170, 198); c.lineTo(170, 226); c.lineTo(86, 226); c.lineTo(86, 198);
      c.bezierCurveTo(78, 188, 62, 178, 62, 144); c.closePath();
    }, IC.bone);
    ink(ctx, poly([[80, 132], [122, 150], [114, 172], [86, 164]]), SC.blood, 10);
    ink(ctx, poly([[176, 132], [134, 150], [142, 172], [170, 164]]), SC.blood, 10);
    line(ctx, [[96, 212], [160, 212]], INK, 9);
    line(ctx, [[128, 200], [128, 224]], INK, 8);
  },
  lust(ctx) {                           // horned heart, short thick tail
    line(ctx, [[160, 206], [198, 222]], INK, 30);
    line(ctx, [[160, 206], [198, 222]], SC.lustLo, 14);
    ink(ctx, poly([[190, 206], [226, 222], [196, 240]]), SC.lustLo, 10);
    ink(ctx, c => { c.moveTo(78, 62); c.quadraticCurveTo(58, 28, 70, 10); c.quadraticCurveTo(88, 34, 98, 54); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(178, 62); c.quadraticCurveTo(198, 28, 186, 10); c.quadraticCurveTo(168, 34, 158, 54); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => {
      c.moveTo(128, 226); c.bezierCurveTo(16, 160, 16, 50, 84, 48);
      c.bezierCurveTo(108, 46, 122, 60, 128, 80); c.bezierCurveTo(134, 60, 148, 46, 172, 48);
      c.bezierCurveTo(240, 50, 240, 160, 128, 226); c.closePath();
    }, SC.lust);
    ink(ctx, ellipse(84, 96, 18, 12, -0.6), SC.lustHi, 0);
  },
  bargain(ctx) {                        // the contract: two lines of writing, one big seal
    ink(ctx, rrect(40, 28, 150, 200, 18), IC.paper);
    line(ctx, [[68, 76], [160, 76]], IC.paperLo, 14);
    line(ctx, [[68, 116], [140, 116]], IC.paperLo, 14);
    ink(ctx, circle(172, 186, 50), SC.blood);
    ink(ctx, poly([[150, 176], [158, 148], [166, 176]]), IC.bone, 7);
    ink(ctx, poly([[178, 176], [186, 148], [194, 176]]), IC.bone, 7);
  },
});

// Thinner rim, bigger sin.
renderMedallion = function (name) {
  const c = newCanvas(256);
  const ctx = c.getContext('2d');
  ink(ctx, circle(128, 128, 114), MED.rim, 10);
  ctx.save();
  ctx.beginPath(); circle(128, 128, 102)(ctx); ctx.clip();
  ctx.fillStyle = MED.disc; ctx.fillRect(0, 0, 256, 256);
  fillEllipse(ctx, 96, 84, 74, 48, MED.discHi, -0.5);
  ctx.restore();
  const sin = newCanvas(256);
  SIN_ICONS[name](sin.getContext('2d'));
  ctx.drawImage(thickenOutline(sin, 6), 128 - 98, 128 - 98, 196, 196);
  return thickenOutline(c, 6);
};

async function previewMedallionsV3() {
  const names = ['greed', 'gluttony', 'pride', 'sloth', 'wrath', 'envy', 'lust', 'bargain'];
  const labels = ['Greed', 'Gluttony', 'Pride', 'Sloth', 'Wrath', 'Envy', 'Lust', 'Bargain'];
  const W = 2000, H = 1180;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310'; g.fillRect(0, 0, W, H);
  const font = px => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => { g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y); };
  text('SINS v3: SIMPLER, BIGGER, THINNER RIM', 60, 70, 40, '#F07A2A');
  names.forEach((n, i) => {
    const x = 60 + i * 240;
    g.drawImage(mipDown(renderMedallion(n), 200), x, 100);
    text(labels[i], x + 100, 340, 26, '#F5E8D2', 'center');
    g.fillStyle = '#2A1C17'; g.fillRect(x + 10, 370, 180, 64);
    [[48, 18], [32, 82], [24, 132]].forEach(([s, dx]) => g.drawImage(mipDown(renderMedallion(n), s), x + 10 + dx, 370 + (64 - s) / 2));
  });
  text('in-game sizes: 48 / 32 / 24 px', 60, 470, 22, '#D8B79B');

  const formulaOn = (cg, lead, icon, slash) => {
    cg.fillStyle = '#3A2418'; cg.textAlign = 'left';
    cg.font = font(100); const wp = cg.measureText(lead).width;
    cg.font = font(66); const ws = slash ? cg.measureText('/').width + 8 : 0;
    const is = 124;
    let cx = (CARD.w - (wp + ws + (icon ? is + 8 : 0))) / 2;
    cg.font = font(100); cg.fillText(lead, cx, 612); cx += wp + 4;
    if (slash) { cg.font = font(66); cg.fillText('/', cx, 600); cx += ws; }
    if (icon) cg.drawImage(mipDown(thickenOutline(renderIcon(icon), 6), is), cx + 4, 512);
  };
  const pactCard = (n, lead, icon) => {
    const c = newCanvas(CARD.w, CARD.h); const cg = c.getContext('2d');
    drawCardFrame(cg);
    cg.save(); cg.beginPath(); rrect(52, 52, CARD.w - 104, CARD.h - 104, 26)(cg); cg.clip();
    cg.globalCompositeOperation = 'multiply'; cg.fillStyle = '#C98A80'; cg.fillRect(0, 0, CARD.w, CARD.h);   // muted reddish parchment
    cg.restore();
    ink(cg, rrect(74, 480, CARD.w - 148, 170, 30), '#F6E7C4', 10);              // cream strip behind the formula
    cg.drawImage(mipDown(renderMedallion(n), 300), (CARD.w - 300) / 2, 110);
    formulaOn(cg, lead, icon, true);
    return c;
  };
  const plainCard = (art, lead, icon) => {
    const c = newCanvas(CARD.w, CARD.h); const cg = c.getContext('2d');
    drawCardFrame(cg);
    cg.drawImage(mipDown(art, 268), (CARD.w - 268) / 2, 130);
    formulaOn(cg, lead, icon, false);
    return c;
  };
  const pacts = [['greed', '+3', 'any'], ['gluttony', '+1', 'tile'], ['sloth', '+1', 'tile'], ['envy', '+1', 'tile'], ['wrath', '+3', 'blight'], ['lust', '+5', 'domain']];
  const others = [plainCard(renderBuilding('altar'), '+', 'heartbeets'), plainCard(mipDown(thickenOutline(renderIcon('charons_coin'), 6), 256), '+3', null), plainCard(renderBuilding('citadel2'), 'Str 2', null)];
  text('PACTS (B: REDDISH PARCHMENT + CREAM STRIP)', 60, 540, 28, '#D8B79B');
  const s = 0.42;
  pacts.forEach(([n, lead, icon], i) => g.drawImage(pactCard(n, lead, icon), 60 + i * 230, 570, CARD.w * s, CARD.h * s));
  text('vs  ALTAR / TREASURE / CITADEL', 1460, 540, 28, '#D8B79B');
  others.forEach((c, i) => g.drawImage(c, 1460 + (i % 2) * 230, 570 + Math.floor(i / 2) * 0, CARD.w * s * (i < 2 ? 1 : 0), CARD.h * s * (i < 2 ? 1 : 0)));
  // a mixed hand, as it would sit in the game
  text('A MIXED HAND', 60, 940, 28, '#D8B79B');
  const hand = [pactCard('envy', '+1', 'tile'), others[0], pactCard('pride', '+4', 'strength'), others[1], others[2], pactCard('bargain', '+18', null), pactCard('wrath', '+3', 'blight')];
  hand.forEach((c, i) => g.drawImage(c, 60 + i * 130, 960, CARD.w * 0.24, CARD.h * 0.24));
  await saveCanvas(sheet, '_sins_v3.png');
  document.title = 'V3 DONE';
}

// ---- v4 (2026-12-04): Greed, Pride, Sloth ----
Object.assign(SIN_ICONS, {
  greed(ctx) {                          // a big clawed hand closing over a coin: the coin still shows
    ink(ctx, circle(116, 148, 84), IC.gold);
    ink(ctx, circle(116, 148, 56), IC.goldLo, 10);
    ink(ctx, poly([[98, 136], [104, 108], [110, 136]]), IC.goldHi, 7);
    ink(ctx, poly([[122, 136], [128, 108], [134, 136]]), IC.goldHi, 7);
    ink(ctx, rrect(94, 134, 44, 34, 12), IC.goldHi, 7);
    line(ctx, [[58, 110], [78, 90]], IC.goldHi, 12);
    // the hand reaches down from the top right; three talons hook over the coin's rim
    const skin = '#8E4FA0';
    ink(ctx, c => { c.moveTo(150, 4); c.bezierCurveTo(250, 0, 256, 80, 222, 110); c.lineTo(150, 80); c.closePath(); }, skin);
    [[156, 70, 120, 66], [190, 92, 168, 104], [218, 108, 210, 140]].forEach(([x, y, tx, ty]) => {
      finger(ctx, [[x + 10, y - 20], [x, y], [(x + tx) / 2, (y + ty) / 2]], 22, skin);
      ink(ctx, poly([[(x + tx) / 2 - 10, (y + ty) / 2 - 4], [(x + tx) / 2 + 10, (y + ty) / 2 + 4], [tx, ty + 16]]), IC.bone, 8);
    });
  },
  pride(ctx) {                          // the horned crown, sized to stay inside the seal
    ctx.save(); ctx.translate(128, 136); ctx.scale(0.86, 0.86); ctx.translate(-128, -136);
    ink(ctx, poly([[40, 200], [40, 100], [86, 144], [128, 74], [170, 144], [216, 100], [216, 200]]), IC.gold);
    ink(ctx, rrect(36, 190, 184, 36, 12), IC.goldLo);
    ink(ctx, c => { c.moveTo(52, 108); c.quadraticCurveTo(24, 70, 44, 38); c.quadraticCurveTo(52, 76, 74, 96); c.closePath(); }, IC.bone, 10);
    ink(ctx, c => { c.moveTo(204, 108); c.quadraticCurveTo(232, 70, 212, 38); c.quadraticCurveTo(204, 76, 182, 96); c.closePath(); }, IC.bone, 10);
    ink(ctx, circle(128, 156, 22), SC.blood, 10);
    line(ctx, [[60, 180], [100, 180]], IC.goldHi, 9);
    ctx.restore();
  },
  sloth(ctx) {                          // a whole eye, the lid sagging over its top half, one big Z
    ink(ctx, c => { c.moveTo(24, 150); c.quadraticCurveTo(128, 50, 232, 150); c.quadraticCurveTo(128, 240, 24, 150); c.closePath(); }, IC.bone);
    ink(ctx, circle(128, 160, 42), SC.sloth, 10);
    ink(ctx, circle(128, 166, 16), INK, 0);
    // eyelid: the upper half of the eye, closed down to just above the pupil
    ink(ctx, c => { c.moveTo(24, 150); c.quadraticCurveTo(128, 50, 232, 150); c.quadraticCurveTo(128, 132, 24, 150); c.closePath(); }, '#C9A0B0');
    line(ctx, [[30, 150], [128, 140], [226, 150]], INK, 12);
    ink(ctx, poly([[160, 10], [228, 10], [228, 28], [188, 66], [230, 66], [230, 84], [158, 84], [158, 66], [198, 28], [160, 28]]), SC.slothHi, 10);
  },
});

async function previewSinsV4() {
  const names = ['greed', 'pride', 'sloth'];
  const W = 1500, H = 760;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310'; g.fillRect(0, 0, W, H);
  const font = px => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => { g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y); };
  text('GREED, PRIDE, SLOTH - v4', 60, 70, 40, '#F07A2A');
  names.forEach((n, i) => {
    const x = 60 + i * 480;
    g.drawImage(mipDown(renderMedallion(n), 260), x, 100);
    text(n[0].toUpperCase() + n.slice(1), x + 130, 400, 30, '#F5E8D2', 'center');
    g.fillStyle = '#2A1C17'; g.fillRect(x + 20, 430, 220, 70);
    [[48, 16], [32, 90], [24, 152]].forEach(([s, dx]) => g.drawImage(mipDown(renderMedallion(n), s), x + 20 + dx, 430 + (70 - s) / 2));
    text('48 / 32 / 24 px', x + 130, 530, 20, '#D8B79B', 'center');
    // the plain sin too, outside the seal (sidebar rows may use it)
    g.drawImage(mipDown(renderSin(n), 120), x + 290, 160);
    text('icon alone', x + 350, 310, 18, '#D8B79B', 'center');
  });
  await saveCanvas(sheet, '_sins_v4.png');
  document.title = 'V4 DONE';
}

// ---- Export for the game (2026-12-04) ----
// Seals for every pact face (Resources/Pacts in Unity), plus two formula icons.
function renderSeal(draw) {
  const c = newCanvas(256);
  const ctx = c.getContext('2d');
  ink(ctx, circle(128, 128, 114), MED.rim, 10);
  ctx.save();
  ctx.beginPath(); circle(128, 128, 102)(ctx); ctx.clip();
  ctx.fillStyle = MED.disc; ctx.fillRect(0, 0, 256, 256);
  fillEllipse(ctx, 96, 84, 74, 48, MED.discHi, -0.5);
  ctx.restore();
  const inner = newCanvas(256);
  draw(inner.getContext('2d'));
  ctx.drawImage(thickenOutline(inner, 6), 128 - 98, 128 - 98, 196, 196);
  return thickenOutline(c, 6);
}

const PACT_EXTRA_ICONS = {
  luxury(ctx) {                         // a gold ring set with a gem: "any luxury"
    ink(ctx, circle(128, 150, 74), IC.gold);
    ink(ctx, circle(128, 150, 46), null, 0);
    ctx.save(); ctx.globalCompositeOperation = 'destination-out';
    ctx.beginPath(); circle(128, 150, 40)(ctx); ctx.fill(); ctx.restore();
    ink(ctx, circle(128, 150, 44), null, 12);
    ink(ctx, poly([[88, 70], [168, 70], [190, 40], [128, 10], [66, 40]]), IC.silk);   // the gem
    line(ctx, [[100, 54], [128, 30]], IC.silkHi, 10);
    line(ctx, [[60, 140], [74, 110]], IC.goldHi, 10);
  },
  border(ctx) {                         // your tile against theirs
    ink(ctx, rrect(18, 58, 112, 140, 18), IC.tile);
    ink(ctx, rrect(126, 58, 112, 140, 18), '#3FB79F');
    line(ctx, [[128, 40], [128, 216]], INK, 18);
    line(ctx, [[128, 40], [128, 216]], '#FF5A3A', 8);
  },
};

async function exportPactArt() {
  const out = [];
  for (const n of ['greed', 'gluttony', 'pride', 'sloth', 'wrath', 'envy', 'lust', 'bargain'])
    out.push(['pact_' + n, renderSeal(SIN_ICONS[n])]);
  for (const r of ['cinders', 'souls', 'heartbeets', 'hellfire', 'ectoplasm', 'bloodwine'])
    out.push(['pact_' + r, renderSeal(ctx => ICONS[r](ctx))]);
  for (const n of Object.keys(PACT_EXTRA_ICONS)) {
    const c = newCanvas(256); PACT_EXTRA_ICONS[n](c.getContext('2d'));
    out.push(['icon_' + n, thickenOutline(c, 6)]);
  }
  for (const [name, canvas] of out) await saveCanvas(canvas, name + '.png');
  document.title = 'PACTS DONE ' + out.length;
}
