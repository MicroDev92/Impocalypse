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
