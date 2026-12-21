// Photographie les maquettes HTML (Exports/maquettes_da/html) en JPEG 1080 × 1920 dans docs/maquettes/da.
// node Tools/maquettes_da/shot.js [début du nom]
const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');

const root = path.resolve(__dirname, '..', '..');
const src = path.join(root, 'Exports', 'maquettes_da', 'html');
const out = path.join(root, 'docs', 'maquettes', 'da');
fs.mkdirSync(out, { recursive: true });

(async () => {
  const only = process.argv[2] || '';
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1080, height: 1920 }, deviceScaleFactor: 1 });
  for (const f of fs.readdirSync(src).filter(n => n.endsWith('.html') && n.startsWith(only)).sort()) {
    await page.goto('file://' + path.join(src, f));
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(150);
    await page.screenshot({ path: path.join(out, f.replace('.html', '.jpg')), type: 'jpeg', quality: 90 });
    console.log(f);
  }
  await browser.close();
})();
