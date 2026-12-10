const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1000, height: 600 } });
  await p.goto('file:///tmp/pw/drag.html');
  const bb = await (await p.$('#btn')).boundingBox();
  await p.mouse.move(bb.x + 3, bb.y + 3); await p.mouse.down(); await p.mouse.move(500, 200, { steps: 8 }); await p.mouse.up();
  const desdeBoton = await p.evaluate(() => JSON.stringify(window.llamadas));
  await p.mouse.move(40, 20); await p.mouse.down(); await p.mouse.move(500, 200, { steps: 8 }); await p.mouse.up();
  const desdeFila = await p.evaluate(() => JSON.stringify(window.llamadas));
  console.log(JSON.stringify({ desdeBoton, desdeFila })); await b.close();
})();
