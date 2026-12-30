// Renders SVG files to PNG. Reads [[svg, png, width, height], ...] from stdin.
const fs = require('fs');
const { chromium } = require('playwright');

(async () => {
  const jobs = JSON.parse(fs.readFileSync(0, 'utf8'));
  const browser = await chromium.launch();
  const page = await browser.newPage();
  for (const [svg, png, width, height] of jobs) {
    await page.setViewportSize({ width, height });
    await page.setContent(`<style>body{margin:0;overflow:hidden}svg{display:block;width:100vw;height:100vh}</style>${fs.readFileSync(svg, 'utf8')}`);
    await page.screenshot({ path: png, omitBackground: true });
  }
  await browser.close();
})();
