// Playground browser verification: execute every bundled example in a real browser and capture
// the rendered result panels, so the stated expected outcomes are checked against actual
// browser execution rather than only native tests.
// Usage: node example-check.js <baseUrl> <outputDir>
const { chromium } = require('D:/temp/pw/node_modules/playwright-core');
const fs = require('fs');
const path = require('path');

const base = process.argv[2];
const outDir = process.argv[3];
if (!base || !outDir) { console.error('usage: node example-check.js <baseUrl> <outputDir>'); process.exit(2); }
fs.mkdirSync(outDir, { recursive: true });

// id -> [page, exampleId, buttonLabel]
const examples = [
    ['ownership', 'cedar', 'ownership', 'Authorize'],
    ['roles', 'cedar', 'roles', 'Authorize'],
    ['hierarchy', 'cedar', 'hierarchy', 'Authorize'],
    ['deny-overrides', 'cedar', 'deny-overrides', 'Authorize'],
    ['context', 'cedar', 'context', 'Authorize'],
    ['invalid-policy', 'cedar', 'invalid-policy', 'Check policies'],
    ['allow-with-errors', 'cedar', 'allow-with-errors', 'Authorize'],
    ['malformed-input', 'cedar', 'malformed-input', 'Authorize'],
    ['lowering', 'dogwood', 'lowering', 'Lower to Cedar'],
    ['fail-closed', 'compare', 'fail-closed', 'Evaluate both'],
    ['agreement', 'compare', 'agreement', 'Evaluate both'],
];

(async () => {
    const browser = await chromium.launch({
        executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
        headless: true,
        args: ['--no-sandbox'],
    });
    const results = [];
    for (const [id, pageName, exampleId, button] of examples) {
        const page = await browser.newPage({ viewport: { width: 1400, height: 1000 } });
        const errors = [];
        page.on('pageerror', e => errors.push(`[pageerror] ${e.message}`));
        page.on('response', r => { if (r.status() >= 400) errors.push(`[http${r.status()}] ${r.url()}`); });
        const url = `${base.replace(/\/$/, '')}/${pageName}?example=${exampleId}`;
        let captured = '<not captured>';
        try {
            await page.goto(url, { waitUntil: 'load', timeout: 120000 });
            await page.waitForFunction(() => !document.querySelector('.boot, .spinner'), null, { timeout: 180000 });
            await page.click(`button:has-text("${button}")`, { timeout: 30000 });
            await page.waitForFunction(
                () => document.querySelector('.result') && !document.querySelector('.actions .spinner'),
                null, { timeout: 120000 });
            await page.waitForTimeout(400);
            const panels = await page.$$eval('.result', nodes => nodes.map(n => n.innerText));
            captured = panels.join('\n---\n');
        } catch (e) {
            errors.push(`[probe] ${e.name}: ${e.message}`);
        }
        fs.writeFileSync(path.join(outDir, `${id}.txt`), `url: ${url}\nbutton: ${button}\n${errors.length ? errors.join('\n') + '\n' : ''}\n${captured}\n`);
        results.push({ id, url, button, errors, captured });
        console.log(`=== ${id} (${pageName}) ===\n${errors.length ? errors.join('\n') + '\n' : ''}${captured}\n`);
        await page.close();
    }
    await browser.close();
})().catch(e => { console.error('FAILED', e); process.exit(1); });