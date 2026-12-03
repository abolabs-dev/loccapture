// Automatic checks for the LocCapture offline viewer.
// Only Node built-in modules. Run: node --test viewer/tests/viewer-core.test.mjs

import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..');
const htmlPath = path.join(repo, 'viewer', 'loccapture-viewer.html');
const samplePath = path.join(repo, 'spec', 'examples', 'sample-v0.1', 'capture.json');

const html = fs.readFileSync(htmlPath, 'utf8');
const sampleText = fs.readFileSync(samplePath, 'utf8');

const CSP = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src blob: data:; base-uri 'none'; form-action 'none'";

// Take the <script id="lc-core"> block and run it in an empty vm context.
function loadCore() {
  const m = /<script id="lc-core">([\s\S]*?)<\/script>/.exec(html);
  assert.ok(m, 'script#lc-core not found');
  const context = vm.createContext({});
  vm.runInContext(m[1], context, { filename: 'lc-core.js' });
  assert.ok(context.LcCore, 'LcCore was not set on globalThis');
  return context.LcCore;
}

const core = loadCore();

// Values from the vm context have other prototypes; copy them into this realm before deep comparisons.
const plain = (v) => JSON.parse(JSON.stringify(v));
const sample = () => JSON.parse(sampleText);
const sortedStrings = (list) => [...list].map(String).sort();
const countBy = (list, fn) => {
  const out = {};
  for (const item of list) {
    const k = fn(item);
    out[k] = (out[k] || 0) + 1;
  }
  return out;
};

test('T-1 sample capture normalizes without errors', () => {
  const r = core.normalizeCapture(sample());
  assert.equal(r.ok, true);
  assert.equal(r.fatal, null);
  assert.deepEqual(plain(r.warnings), []);
  assert.equal(r.nodes.length, 32);
  assert.deepEqual(plain(r.stats), { total: 32, withKey: 7, withoutKey: 25 });

  const keyed = r.nodes.filter((n) => n.keyStatus === 'valid');
  assert.equal(keyed.length, 7);
  assert.deepEqual(countBy(keyed, (n) => n.key.source), { config: 5, 'unity-localization': 2 });

  assert.deepEqual(countBy(r.nodes, (n) => n.overflow), { clip: 25, visible: 5, shrink: 1, ellipsis: 1 });
  assert.equal(r.nodes.filter((n) => n.corners !== null).length, 2);

  const full = r.images.full;
  const off = r.nodes.filter((n) => core.screenPosition(n.rect, full.width, full.height) === 'off');
  assert.equal(off.length, 1);
  assert.equal(off[0].text, 'This text is outside the screen');
  assert.equal(off[0].position, 'off');
});

test('T-2 keyLabel for the sample keys', () => {
  const nodes = sample().nodes;
  const labels = nodes.filter((n) => n.key !== null).map((n) => core.keyLabel(n.key));
  assert.equal(labels.length, 7);
  assert.deepEqual(sortedStrings(labels), sortedStrings([
    'demo.start',
    'Quit',
    'UI / demo.shop',
    'Common / demo.help',
    'demo.about',
    'LcDemoStrings / demo.loc.title',
    'LcDemoStrings / demo.loc.subtitle'
  ]));

  const settings = nodes.find((n) => n.text === 'Settings');
  assert.equal(core.keyLabel(settings.key), 'No key');
  const r = core.normalizeCapture(sample());
  assert.equal(r.nodes.find((n) => n.text === 'Settings').keyLabel, 'No key');
});

test('T-3 unsupported specVersion is fatal and names the value', () => {
  const cases = [
    { value: '0.2', expect: 'is "0.2"' },
    { value: '1.0', expect: 'is "1.0"' },
    { value: 0.1, expect: 'is 0.1 (number)' },
    { value: undefined, expect: 'is missing' }
  ];
  for (const c of cases) {
    const json = sample();
    if (c.value === undefined) delete json.specVersion; else json.specVersion = c.value;
    const r = core.normalizeCapture(json);
    assert.equal(r.ok, false, `specVersion ${String(c.value)} should be fatal`);
    assert.equal(typeof r.fatal, 'string');
    assert.ok(r.fatal.includes(c.expect), `message "${r.fatal}" should contain ${c.expect}`);
  }
});

test('T-4 images', () => {
  // noText: null means no text-free image, without a warning.
  let json = sample();
  json.images.noText = null;
  let r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  assert.equal(r.images.noText, null);
  assert.deepEqual(plain(r.warnings), []);

  // full.file with a folder is fatal.
  json = sample();
  json.images.full.file = 'sub/screen_full.png';
  r = core.normalizeCapture(json);
  assert.equal(r.ok, false);
  assert.equal(typeof r.fatal, 'string');

  // Invalid noText becomes "no text-free image" with a warning.
  for (const bad of [{ file: 'screen_notext.png', width: 0, height: 1080 }, { file: 'a/b.png', width: 1920, height: 1080 }, 'screen_notext.png']) {
    json = sample();
    json.images.noText = bad;
    r = core.normalizeCapture(json);
    assert.equal(r.ok, true);
    assert.equal(r.images.noText, null);
    assert.equal(r.warnings.length, 1);
    assert.ok(r.warnings[0].includes('noText'));
  }

  // imageSizeWarning
  const meta = sample().images.full;
  assert.equal(core.imageSizeWarning(meta, 1920, 1080), null);
  const w = core.imageSizeWarning(meta, 1280, 720);
  assert.equal(typeof w, 'string');
  assert.ok(w.includes('screen_full.png') && w.includes('1280') && w.includes('1920'));

  // missingImages
  const images = core.normalizeCapture(sample()).images;
  const allNames = ['capture.json', 'screen_full.png', 'screen_notext.png'];
  assert.deepEqual(plain(core.missingImages(images, allNames)), []);
  assert.deepEqual(plain(core.missingImages(images, ['capture.json', 'screen_notext.png'])),
    [{ kind: 'full', file: 'screen_full.png' }]);
  assert.deepEqual(plain(core.missingImages(images, ['capture.json', 'screen_full.png'])),
    [{ kind: 'noText', file: 'screen_notext.png' }]);
  assert.deepEqual(plain(core.missingImages(images, ['capture.json'])),
    [{ kind: 'full', file: 'screen_full.png' }, { kind: 'noText', file: 'screen_notext.png' }]);

  const noTextNull = sample();
  noTextNull.images.noText = null;
  const images2 = core.normalizeCapture(noTextNull).images;
  assert.deepEqual(plain(core.missingImages(images2, ['capture.json', 'screen_full.png'])), []);
  assert.deepEqual(plain(core.missingImages(images2, ['capture.json'])),
    [{ kind: 'full', file: 'screen_full.png' }]);
});

test('T-5 several captures: grouping and sorting', () => {
  const paths = [
    'out/20261202T090000Z_B/capture.json',
    'out/20261202T090000Z_B/screen_full.png',
    'out/20261201T080000Z_A/capture.json',
    'out/20261201T080000Z_A/screen_full.png',
    'out/20261201T080000Z_A/screen_notext.png',
    'out/20261201T080000Z_A/debug/extra.png',
    'out/day2/run1/20261203T100000Z_C/capture.json',
    'out/day2/run1/20261203T100000Z_C/screen_full.png',
    'out/notes/readme.txt',
    'out/notes/picture.png'
  ];
  const groups = plain(core.groupCaptureFiles(paths));
  assert.equal(groups.length, 3);
  const byDir = Object.fromEntries(groups.map((g) => [g.dir, g]));
  assert.deepEqual(Object.keys(byDir).sort(), [
    'out/20261201T080000Z_A',
    'out/20261202T090000Z_B',
    'out/day2/run1/20261203T100000Z_C'
  ]);
  assert.deepEqual(byDir['out/20261201T080000Z_A'].files.map((f) => f.name).sort(),
    ['capture.json', 'screen_full.png', 'screen_notext.png']);
  assert.deepEqual(byDir['out/20261202T090000Z_B'].files.map((f) => f.name).sort(),
    ['capture.json', 'screen_full.png']);
  assert.deepEqual(byDir['out/day2/run1/20261203T100000Z_C'].files.map((f) => f.name).sort(),
    ['capture.json', 'screen_full.png']);
  assert.equal(byDir['out/day2/run1/20261203T100000Z_C'].name, '20261203T100000Z_C');
  assert.equal(byDir['out/day2/run1/20261203T100000Z_C'].jsonPath, 'out/day2/run1/20261203T100000Z_C/capture.json');
  for (const g of groups) {
    for (const f of g.files) assert.ok(paths.includes(f.path));
  }

  const list = [
    { dir: 'z-no-time', capturedAt: null },
    { dir: 'c', capturedAt: '2026-12-03T10:00:00Z' },
    { dir: 'bad-time', capturedAt: 'yesterday' },
    { dir: 'a', capturedAt: '2026-12-01T08:00:00.250Z' },
    { dir: 'b', capturedAt: '2026-12-02T09:00:00Z' },
    { dir: 'a-no-time' }
  ];
  const sorted = plain(core.sortCaptures(list)).map((x) => x.dir);
  assert.deepEqual(sorted, ['a', 'b', 'c', 'a-no-time', 'bad-time', 'z-no-time']);
  assert.equal(list[0].dir, 'z-no-time', 'sortCaptures must not change its input');
});

test('T-6 CSP and offline (static checks on the HTML text)', () => {
  // 1. Exactly one CSP meta, with the frozen content.
  const cspTags = html.match(/<meta[^>]*http-equiv\s*=\s*["']?Content-Security-Policy["']?[^>]*>/gi) || [];
  assert.equal(cspTags.length, 1);
  assert.equal((html.match(/Content-Security-Policy/gi) || []).length, 1);
  const content = /content="([^"]*)"/.exec(cspTags[0]);
  assert.ok(content);
  assert.equal(content[1], CSP);

  // 2. Inside <head>, only <meta charset="utf-8"> comes before it.
  const headStart = html.indexOf('<head>');
  const cspAt = html.indexOf(cspTags[0]);
  assert.ok(headStart >= 0 && cspAt > headStart);
  const before = html.slice(headStart + '<head>'.length, cspAt).trim();
  assert.equal(before, '<meta charset="utf-8">');
  assert.ok(!/<(script|style|link)\b/i.test(html.slice(0, cspAt)));

  // 3. No <script> has a src attribute.
  const scripts = html.match(/<script\b[^>]*>/gi) || [];
  assert.ok(scripts.length >= 2);
  for (const s of scripts) assert.ok(!/\ssrc\s*=/i.test(s), `script tag with src: ${s}`);

  // 4. Forbidden words and remote addresses.
  const forbidden = [
    'innerHTML', 'outerHTML', 'insertAdjacentHTML', 'document.write', 'eval(', 'new Function',
    'fetch(', 'XMLHttpRequest', 'WebSocket', 'EventSource', 'sendBeacon', 'import(', 'new Worker',
    '<iframe', '<form', '@import', 'http://', 'https://'
  ];
  for (const word of forbidden) {
    assert.equal(html.indexOf(word), -1, `found forbidden text: ${word}`);
  }
  assert.ok(!/\b(src|href)\s*=\s*["']?\s*\/\//i.test(html), 'src or href starting with //');
  assert.ok(!/url\(\s*["']?\s*\/\//i.test(html), 'url( starting with //');
});

test('T-7 fontPx', () => {
  assert.equal(core.fontPx(18, 1.4711), 26.5);
  assert.equal(core.fontPx(null, 1.5), null);
  assert.equal(core.fontPx(18, null), null);
  assert.equal(core.fontPx(NaN, 1.5), null);
  assert.equal(core.fontPx(18, NaN), null);
  assert.equal(core.fontPx('18', 1.5), null);
  assert.equal(core.fontPx(18, '1.5'), null);
});

test('T-8 structure and type checks', () => {
  // Fatal top-level problems; never throws.
  for (const top of [[], null, 'x', 42]) {
    const r = core.normalizeCapture(top);
    assert.equal(r.ok, false, `top level ${JSON.stringify(top)} should be fatal`);
    assert.equal(typeof r.fatal, 'string');
  }
  let json = sample();
  json.nodes = {};
  assert.equal(core.normalizeCapture(json).ok, false);
  json = sample();
  delete json.images;
  assert.equal(core.normalizeCapture(json).ok, false);

  // A parse error from the UI is fatal and keeps the browser message.
  const pe = core.normalizeCapture(undefined, 'Unexpected token } in JSON at position 10');
  assert.equal(pe.ok, false);
  assert.ok(pe.fatal.includes('Unexpected token } in JSON at position 10'));

  const base = sample();
  const indexOfText = (t) => base.nodes.findIndex((n) => n.text === t);

  // rect removed: node skipped, warning names its index.
  const iRect = indexOfText('Settings');
  json = sample();
  delete json.nodes[iRect].rect;
  let r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  assert.equal(r.nodes.length, 31);
  assert.ok(r.warnings.some((w) => w.includes(`nodes[${iRect}]`) && w.includes('rect')));
  assert.ok(!r.nodes.some((n) => n.index === iRect));

  // text is a number.
  const iText = indexOfText('Help');
  json = sample();
  json.nodes[iText].text = 123;
  r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  assert.equal(r.nodes.length, 32);
  let n = r.nodes.find((x) => x.index === iText);
  assert.equal(n.textDisplay, '—');
  assert.equal(n.searchText, '');
  assert.ok(r.warnings.some((w) => w.includes(`nodes[${iText}]`) && w.includes('text')));

  // key is {}.
  const iKey = indexOfText('Start Game');
  json = sample();
  json.nodes[iKey].key = {};
  r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  n = r.nodes.find((x) => x.index === iKey);
  assert.equal(n.keyStatus, 'invalid');
  assert.equal(n.keyLabel, 'Invalid key');
  assert.equal(r.stats.withKey, 6);
  assert.equal(r.stats.withoutKey, 26);
  assert.ok(r.warnings.some((w) => w.includes(`nodes[${iKey}]`) && w.includes('key')));

  // corners has 3 points: ignored, box from rect, warning; pickNodeAt uses rect.
  const iCorners = indexOfText('World Space canvas text');
  // (105, 630) is inside this node's rect but outside its corners (above the slanted top edge).
  const px = 105, py = 630;
  r = core.normalizeCapture(sample());
  n = r.nodes.find((x) => x.index === iCorners);
  assert.notEqual(core.pickNodeAt(r.nodes, px, py), n, 'with valid corners the point is outside the quad');
  json = sample();
  json.nodes[iCorners].corners = json.nodes[iCorners].corners.slice(0, 3);
  r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  n = r.nodes.find((x) => x.index === iCorners);
  assert.equal(n.corners, null);
  assert.ok(r.warnings.some((w) => w.includes(`nodes[${iCorners}]`) && w.includes('corners')));
  assert.equal(core.pickNodeAt(r.nodes, px, py), n);

  // overflow "wrap": shown as is, with a warning.
  const iOverflow = indexOfText('Exit');
  json = sample();
  json.nodes[iOverflow].overflow = 'wrap';
  r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  n = r.nodes.find((x) => x.index === iOverflow);
  assert.equal(n.overflow, 'wrap');
  assert.equal(n.overflowKnown, false);
  assert.ok(r.warnings.some((w) => w.includes(`nodes[${iOverflow}]`) && w.includes('wrap')));

  // pickNodeAt returns the smallest of overlapping boxes.
  const big = { rect: { x: 0, y: 0, w: 100, h: 100 }, corners: null };
  const small = { rect: { x: 10, y: 10, w: 20, h: 20 }, corners: null };
  assert.equal(core.pickNodeAt([small, big], 15, 15), small);
  assert.equal(core.pickNodeAt([big, small], 15, 15), small);
  assert.equal(core.pickNodeAt([big, small], 50, 50), big);
  assert.equal(core.pickNodeAt([big, small], 500, 500), null);

  // app removed: not fatal, name, version and platform shown as a dash.
  json = sample();
  delete json.app;
  r = core.normalizeCapture(json);
  assert.equal(r.ok, true);
  assert.equal(r.fatal, null);
  assert.equal(r.header.appName, '—');
  assert.equal(r.header.appVersion, '—');
  assert.equal(r.header.platform, '—');
});
