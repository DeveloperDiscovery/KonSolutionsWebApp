const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1600, height: 900 } });
  await p.goto('file:///tmp/pw/maqueta.html');
  const r = await p.evaluate(() => { const g = s => document.querySelector(s).getBoundingClientRect();
    return { plano_top: g('.kx-pl-plano').top, plano_bottom: g('.kx-pl-plano').bottom, panel_bottom: g('.kx-pl-panel').bottom, pie_bottom: g('#pie').bottom, botones_top: g('.mud-dialog-actions').top, ventana: innerHeight }; });
  console.log(JSON.stringify(r)); await b.close();
})();
