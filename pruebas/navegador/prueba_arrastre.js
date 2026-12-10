const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1000, height: 600 } });
  await p.goto('file:///tmp/pw/drag.html');
  // 1) arrastrar la unidad 11 y soltar dentro del plano
  await p.mouse.move(60, 20); await p.mouse.down(); await p.mouse.move(150, 80, { steps: 5 }); await p.mouse.move(500, 200, { steps: 8 });
  const fantasma = await p.evaluate(() => document.body.lastElementChild && document.body.lastElementChild.style.position === 'fixed');
  const resalte = await p.evaluate(() => document.getElementById('plano').style.outline);
  await p.mouse.up();
  const r1 = await p.evaluate(() => JSON.stringify(window.llamadas));
  // 2) soltar FUERA del plano no llama
  await p.evaluate(() => window.llamadas.length = 0);
  await p.mouse.move(60, 20); await p.mouse.down(); await p.mouse.move(100, 300, { steps: 6 }); await p.mouse.up();
  const r2 = await p.evaluate(() => JSON.stringify(window.llamadas));
  // 3) un clic simple (sin arrastrar) no llama y conserva el click
  await p.mouse.click(60, 62); const r3 = await p.evaluate(() => JSON.stringify({ llamadas: window.llamadas, clicks: window.clicks }));
  // 4) arrastrar desde el boton + no inicia arrastre
  await p.mouse.move(150, 20); await p.mouse.down(); await p.mouse.move(500, 200, { steps: 6 }); await p.mouse.up();
  const r4 = await p.evaluate(() => JSON.stringify(window.llamadas));
  const limpio = await p.evaluate(() => document.querySelectorAll('div[style*="fixed"]').length);
  console.log(JSON.stringify({ fantasma, resalte, soltar_en_plano: r1, soltar_fuera: r2, clic: r3, desde_boton: r4, fantasmas_restantes: limpio }, null, 1));
  await b.close();
})();
