'use strict';
// Altar and Refinery (2026-12-03). After playtest 3 the red barn meant nothing:
// it stood for the common farm, the luxury farm and (as a stall) the bazaar.
//  - Altar: the common farm and the bazaar merged. A stone altar with a glowing
//    summoning ring - it conjures a resource onto dead ground. What it conjures
//    is the card's formula ("+[icon]"), not the art.
//  - Refinery: an iron cauldron on a fire, a gold rim (the luxury colour) and a
//    glowing brew - it boils a base resource into a luxury.
// Same rules as the other buildings: one blunt silhouette, one bright accent.

Object.assign(BUILDINGS, {
  altar(ctx) {
    // the glow above the ring, behind everything
    ctx.save();
    const g = ctx.createRadialGradient(512, 360, 20, 512, 360, 330);
    g.addColorStop(0, 'rgba(255,190,90,0.55)');
    g.addColorStop(1, 'rgba(255,120,40,0)');
    ctx.fillStyle = g;
    ctx.fillRect(140, 20, 744, 620);
    ctx.restore();

    // the slab: a wide top, a narrower block, a plinth
    ink(ctx, rrect(170, 800, 684, 96, 22), BC.stoneLo, BO);
    ink(ctx, poly([[262, 808], [300, 560], [724, 560], [762, 808]]), BC.stone, BO);
    line(ctx, [[340, 610], [320, 770]], BC.stoneHi, 18);
    ink(ctx, rrect(150, 470, 724, 110, 26), BC.stoneHi, BO);
    // horns on the corners
    bothSides(ctx, () => ink(ctx, shape(c => {
      c.moveTo(178, 486);
      c.bezierCurveTo(110, 430, 100, 330, 150, 270);
      c.bezierCurveTo(170, 350, 214, 410, 262, 470);
      c.closePath();
    }), BC.bone, 26));
    // the summoning ring lying on the slab, and the flame it calls up
    ink(ctx, ellipse(512, 470, 230, 52), BC.dark, 26);
    ctx.lineWidth = 22;
    ctx.strokeStyle = BC.ember;
    ctx.beginPath(); ellipse(512, 470, 186, 36)(ctx); ctx.stroke();
    ink(ctx, shape(c => {
      c.moveTo(430, 470);
      c.bezierCurveTo(400, 360, 470, 300, 452, 200);
      c.bezierCurveTo(520, 250, 540, 300, 528, 340);
      c.bezierCurveTo(560, 300, 580, 260, 576, 214);
      c.bezierCurveTo(640, 300, 630, 410, 594, 470);
      c.closePath();
    }), BC.ember, 26);
    ink(ctx, shape(c => {
      c.moveTo(470, 466);
      c.bezierCurveTo(460, 410, 500, 380, 500, 330);
      c.bezierCurveTo(540, 380, 570, 420, 556, 466);
      c.closePath();
    }), BC.emberHi, 0);
    // two stubby candles on the corners of the slab
    bothSides(ctx, () => {
      ink(ctx, rrect(196, 380, 54, 96, 12), BC.bone, 22);
      ink(ctx, shape(c => { c.moveTo(223, 380); c.quadraticCurveTo(196, 340, 223, 300); c.quadraticCurveTo(250, 340, 223, 380); c.closePath(); }), BC.emberHi, 16);
    });
  },

  refinery(ctx) {
    // fire under the pot
    ink(ctx, shape(c => {
      c.moveTo(300, 890);
      c.bezierCurveTo(300, 800, 360, 760, 350, 690);
      c.bezierCurveTo(420, 740, 440, 790, 450, 820);
      c.bezierCurveTo(470, 760, 500, 720, 512, 660);
      c.bezierCurveTo(540, 720, 560, 760, 576, 820);
      c.bezierCurveTo(590, 780, 610, 740, 674, 690);
      c.bezierCurveTo(664, 760, 724, 800, 724, 890);
      c.closePath();
    }), BC.ember, BO);
    // legs
    post(ctx, [[300, 760], [250, 890]], BC.stoneLo, 26);
    post(ctx, [[724, 760], [774, 890]], BC.stoneLo, 26);
    // the pot
    ink(ctx, shape(c => {
      c.moveTo(170, 400);
      c.bezierCurveTo(150, 640, 300, 800, 512, 800);
      c.bezierCurveTo(724, 800, 874, 640, 854, 400);
      c.closePath();
    }), '#4A4252', BO);
    line(ctx, [[250, 470], [276, 620]], '#6E6578', 26);
    // gold rim: luxury
    ink(ctx, rrect(130, 360, 764, 84, 42), BC.gold, BO);
    line(ctx, [[180, 384], [420, 384]], '#FFE08A', 14);
    // the brew, glowing above the rim, with two bubbles
    ink(ctx, shape(c => {
      c.moveTo(196, 364);
      c.bezierCurveTo(260, 250, 380, 300, 440, 250);
      c.bezierCurveTo(520, 190, 600, 290, 680, 250);
      c.bezierCurveTo(760, 220, 820, 300, 828, 364);
      c.closePath();
    }), BC.emberHi, BO);
    ink(ctx, circle(400, 196, 44), BC.emberHi, 24);
    ink(ctx, circle(620, 140, 30), BC.emberHi, 22);
  },
});

// ---------------------------------------------------------------------------
// Review sheet: old vs new art, then the hand cards at real size and at 3x.
// ---------------------------------------------------------------------------
async function previewAltarSheet() {
  const W = 1900, H = 1500;
  const sheet = newCanvas(W, H);
  const g = sheet.getContext('2d');
  g.fillStyle = '#1E1310';
  g.fillRect(0, 0, W, H);
  const font = (px) => `${px}px "Luckiest Guy", "Arial Black", sans-serif`;
  const text = (s, x, y, px, col = '#F5E8D2', align = 'left') => {
    g.font = font(px); g.fillStyle = col; g.textAlign = align; g.fillText(s, x, y);
  };

  // --- row 1: art, old vs new
  text('BEFORE', 60, 70, 40, '#D8B79B');
  text('AFTER', 1000, 70, 40, '#F07A2A');
  const old = [['Farm', 'farm'], ['Bazaar', 'bazaar'], ['Luxury farm', 'farm']];
  const now = [['Altar', 'altar'], ['Altar (any)', 'altar'], ['Refinery', 'refinery']];
  old.forEach(([label, n], i) => {
    g.drawImage(mipDown(renderBuilding(n), 260), 60 + i * 290, 100);
    text(label, 60 + i * 290 + 130, 400, 26, '#D8B79B', 'center');
  });
  now.forEach(([label, n], i) => {
    g.drawImage(mipDown(renderBuilding(n), 260), 1000 + i * 290, 100);
    text(label, 1000 + i * 290 + 130, 400, 26, '#F5E8D2', 'center');
  });

  // --- row 2: hand cards. A card is 130 x 190; the art box ~67 x 58 near the
  // top, the label under it. Drawn at 2x for the "real size" row (the game
  // shows them at ~1.4-2x on desktop) and the formula follows Card.cs.
  const cardImg = (art, band, formula, oldLabel) => {
    const c = newCanvas(CARD.w, CARD.h);
    const cg = c.getContext('2d');
    drawCardFrame(cg);
    if (band) { cg.fillStyle = band; cg.fillRect(60, 60, CARD.w - 120, 36); }
    const box = 268;
    cg.drawImage(mipDown(art, box), (CARD.w - box) / 2, 130);
    cg.textAlign = 'center';
    cg.fillStyle = '#3A2418';
    if (oldLabel) {
      cg.font = font(oldLabel.length > 8 ? 54 : 70);
      cg.fillText(oldLabel, CARD.w / 2, 560);
      return c;
    }
    // formula: "+N" then "/" then the icon, centred
    const parts = [];
    cg.font = font(104);
    const plus = formula.plus, wPlus = cg.measureText(plus).width;
    cg.font = font(72);
    const wSlash = formula.slash ? cg.measureText('/').width + 8 : 0;
    const icon = 126, total = wPlus + wSlash + icon + 10;
    let x = (CARD.w - total) / 2;
    cg.textAlign = 'left';
    cg.font = font(104); cg.fillText(plus, x, 600); x += wPlus + 4;
    if (formula.slash) { cg.font = font(72); cg.fillText('/', x, 590); x += wSlash; }
    cg.drawImage(mipDown(thickenOutline(renderIcon(formula.icon), 6), icon), x + 6, 500);
    return c;
  };
  const pactArt = renderBuilding('pact');
  const cards = [
    ['Altar', cardImg(renderBuilding('altar'), RES_COLOR.heartbeets, { plus: '+', icon: 'heartbeets' })],
    ['Altar (any)', cardImg(renderBuilding('altar'), null, { plus: '+', icon: 'any' })],
    ['Refinery', cardImg(renderBuilding('refinery'), RES_COLOR.cinders, { plus: '+', icon: 'hellfire' })],
    ['Pact', cardImg(pactArt, RES_COLOR.souls, { plus: '+4', slash: true, icon: 'ectoplasm' })],
    ['Pact', cardImg(pactArt, null, { plus: '+2', slash: true, icon: 'strength' })],
  ];
  const oldCards = [
    ['Farm', cardImg(renderBuilding('farm'), RES_COLOR.heartbeets, null, 'HEARTBEETS')],
    ['Bazaar', cardImg(renderBuilding('bazaar'), null, null, 'BAZAAR')],
  ];

  text('HAND CARDS AT GAME SIZE', 60, 500, 32, '#D8B79B');
  const real = 0.25 * 1.6;                     // 520 px authored = 4x; shown ~1.6x
  oldCards.forEach(([l, c], i) => {
    g.drawImage(c, 60 + i * 230, 530, CARD.w * real, CARD.h * real);
  });
  text('before', 60 + 219, 870, 22, '#D8B79B', 'center');
  cards.forEach(([l, c], i) => {
    g.drawImage(c, 560 + i * 230, 530, CARD.w * real, CARD.h * real);
  });
  text('after', 560 + 2 * 230 + 104, 870, 22, '#F07A2A', 'center');

  text('THE SAME, LARGER', 60, 940, 32, '#D8B79B');
  cards.forEach(([l, c], i) => {
    g.drawImage(c, 60 + i * 370, 970, CARD.w * 0.65, CARD.h * 0.65);
    text(l, 60 + i * 370 + CARD.w * 0.325, 1480, 24, '#F5E8D2', 'center');
  });

  await saveCanvas(sheet, '_altar_sheet.png');
  document.title = 'SHEET DONE';
}
