// FEAS02 browser probe: loads a /run page in headless Chrome, waits for the results <pre>,
// captures page text, console, pageerrors, requests and resource metrics (incl. per-asset
// transferSize/encodedBodySize and durations for size + latency evidence).
const { chromium } = require('D:/temp/pw/node_modules/playwright-core');

const url = process.argv[2];
const waitMs = Number(process.argv[3] || 300000);
const out = process.argv[4];
if (!url) { console.error('usage: node probe-run.js <url> [waitMs] [outFile]'); process.exit(2); }

(async () => {
  const browser = await chromium.launch({
    executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    headless: true,
    args: ['--no-sandbox']
  });
  const page = await browser.newPage();
  const logs = [];
  const requests = [];
  page.on('console', m => logs.push(`[console.${m.type()}] ${m.text()}`));
  page.on('pageerror', e => logs.push(`[pageerror] ${e.message}\n${e.stack || ''}`));
  page.on('request', r => requests.push(`${r.method()} ${r.url()}`));
  page.on('requestfailed', r => logs.push(`[requestfailed] ${r.url()} ${r.failure()?.errorText}`));
  page.on('response', r => { if (r.status() >= 400) logs.push(`[http${r.status()}] ${r.url()}`); });
  page.on('crash', () => logs.push('[crash] page crashed'));

  let text = '<not captured>';
  let metrics = {};
  const started = Date.now();
  try {
    await page.goto(url, { waitUntil: 'load', timeout: waitMs });
    await page.waitForFunction(() => {
      const pre = document.querySelector('pre');
      return pre && pre.textContent && pre.textContent.trim() !== 'not run';
    }, null, { timeout: waitMs });
    text = await page.locator('pre').textContent();
  } catch (e) {
    logs.push(`[probe] ${e.name}: ${e.message}`);
    try { text = await page.locator('body').innerText({ timeout: 5000 }); } catch {}
  }
  const elapsed = Date.now() - started;
  try {
    metrics = await page.evaluate(() => ({
      resources: performance.getEntriesByType('resource')
        .map(e => ({ name: e.name.split('/').pop(), transferSize: e.transferSize, encodedBodySize: e.encodedBodySize, decodedBodySize: e.decodedBodySize, duration: Math.round(e.duration) })),
      nav: performance.getEntriesByType('navigation').map(e => ({
        responseStart: Math.round(e.responseStart), domContentLoaded: Math.round(e.domContentLoadedEventEnd),
        load: Math.round(e.loadEventEnd), transferSize: e.transferSize
      })),
      memory: performance.memory ? { usedJSHeapSize: performance.memory.usedJSHeapSize, totalJSHeapSize: performance.memory.totalJSHeapSize } : null
    }));
  } catch {}
  const outText =
    `=== URL ===\n${url}\n=== PAGE TEXT ===\n${text}\n=== ELAPSED_MS === ${elapsed}\n=== LOGS ===\n${logs.join('\n')}\n=== REQUESTS ===\n${requests.join('\n')}\n=== METRICS ===\n${JSON.stringify(metrics, null, 2)}\n`;
  if (out) require('fs').writeFileSync(out, outText);
  console.log(outText);
  await browser.close();
})().catch(e => { console.error('FAILED', e); process.exit(1); });
