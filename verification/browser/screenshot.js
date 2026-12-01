// Playground browser verification: navigate each playground surface, capture the rendered page
// text and a screenshot, and record console/page errors and failing responses.
// Usage: node screenshot.js <baseUrl> <outputDir>
const { chromium } = require('D:/temp/pw/node_modules/playwright-core');
const fs = require('fs');
const path = require('path');

const base = process.argv[2];
const outDir = process.argv[3];
if (!base || !outDir) { console.error('usage: node screenshot.js <baseUrl> <outputDir>'); process.exit(2); }
fs.mkdirSync(outDir, { recursive: true });

const targets = [
    { name: 'overview', path: '' },
    { name: 'cedar', path: 'cedar?example=ownership' },
    { name: 'dogwood', path: 'dogwood?example=lowering' },
    { name: 'compare', path: 'compare?example=fail-closed' },
    { name: 'verify', path: 'verify' },
];

(async () => {
    const browser = await chromium.launch({
        executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
        headless: true,
        args: ['--no-sandbox'],
    });
    const summary = [];
    for (const target of targets) {
        const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
        const logs = [];
        page.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') logs.push(`[console.${m.type()}] ${m.text()}`); });
        page.on('pageerror', e => logs.push(`[pageerror] ${e.message}`));
        page.on('response', r => { if (r.status() >= 400) logs.push(`[http${r.status()}] ${r.url()}`); });
        const url = base.replace(/\/$/, '') + '/' + target.path;
        const started = Date.now();
        let text = '<not captured>';
        try {
            await page.goto(url, { waitUntil: 'load', timeout: 120000 });
            await page.waitForFunction(() => !document.querySelector('.boot, .spinner'), null, { timeout: 180000 }).catch(() => { });
            await page.waitForTimeout(target.name === 'verify' ? 40000 : 2500);
            text = (await page.locator('body').innerText({ timeout: 10000 })).slice(0, 4000);
            await page.screenshot({ path: path.join(outDir, `${target.name}.png`), fullPage: true });
        } catch (e) {
            logs.push(`[probe] ${e.name}: ${e.message}`);
        }
        summary.push({ target: target.name, url, elapsedMs: Date.now() - started, logs, text });
        await page.close();
    }
    const out = summary.map(s =>
        `=== ${s.target} (${s.url}) ${s.elapsedMs} ms ===\n${s.logs.length ? s.logs.join('\n') : '(no errors)'}\n--- text ---\n${s.text}\n`).join('\n');
    fs.writeFileSync(path.join(outDir, 'browser-surfaces.txt'), out);
    console.log(out);
    await browser.close();
})().catch(e => { console.error('FAILED', e); process.exit(1); });