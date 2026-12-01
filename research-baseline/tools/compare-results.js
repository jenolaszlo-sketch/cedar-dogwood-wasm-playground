// FEAS02: diff the native (win-x64) scenario results against the browser scenario results
// extracted from a probe log (text after "=== RESULTS JSON ===").
// Keys starting with "env." are platform/timing-specific and ignored.
// usage: node compare-results.js <nativeResults.json> <browserProbeLog.txt>
const fs = require('fs');

const native = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
const log = fs.readFileSync(process.argv[3], 'utf8');
const marker = '=== RESULTS JSON ===';
const idx = log.indexOf(marker);
if (idx < 0) { console.error('no RESULTS JSON in probe log'); process.exit(2); }
let end = log.indexOf('\n===', idx + marker.length);
if (end < 0) end = log.length;
const browser = JSON.parse(log.slice(idx + marker.length, end).trim());

const skip = (k) => k.startsWith('env.');
// Documented platform-variance normalizations (not behavioral differences):
//  - *.determining lists are sets; iteration order differs across runtimes -> sort items.
//  - guard.deepJsonEntities embeds a System.Text.Json message whose wording differs between
//    the desktop and browser runtimes; both are JsonReaderException depth-64 rejections ->
//    compare only the stable prefix and the exception class.
function norm(k, v) {
  if (typeof v !== 'string') return v;
  if (k.endsWith('.determining')) return v.split(',').sort().join(',');
  if (k === 'guard.deepJsonEntities')
    return v.replace(/: .*/s, ': <JsonReaderException depth-64 message text varies by runtime>');
  return v;
}
const keys = new Set([...Object.keys(native), ...Object.keys(browser)].filter(k => !skip(k)));
let mismatches = 0;
for (const k of [...keys].sort()) {
  const a = skip(k) ? undefined : JSON.stringify(norm(k, native[k]));
  const b = skip(k) ? undefined : JSON.stringify(norm(k, browser[k]));
  if (a !== b) {
    mismatches++;
    console.log(`MISMATCH ${k}:\n  native : ${a}\n  browser: ${b}`);
  }
}
console.log(`compared ${keys.size} keys (env.* ignored): ${mismatches === 0 ? 'ALL MATCH' : mismatches + ' MISMATCHES'}`);
console.log('--- platform-specific (env.*) values, for the record ---');
for (const k of Object.keys(native).filter(k => k.startsWith('env.'))) console.log(`native  ${k} = ${JSON.stringify(native[k])}`);
for (const k of Object.keys(browser).filter(k => k.startsWith('env.'))) console.log(`browser ${k} = ${JSON.stringify(browser[k])}`);
process.exit(mismatches === 0 ? 0 : 1);
