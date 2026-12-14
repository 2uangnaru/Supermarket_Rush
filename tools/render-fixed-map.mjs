import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { join } from 'node:path';
import { deflateSync } from 'node:zlib';

const [layoutFile, output] = process.argv.slice(2);
const route = Array.from(readFileSync(layoutFile, 'utf8').matchAll(/new RoutePoint\((\d+), (\d+), (\d+)\)/g),
    ([, y, x, width]) => ({ y: +y, x: +x, width: +width }));
if (route.length < 6) throw new Error('Missing the measured Pot-Free path');
mkdirSync(output, { recursive: true });

const crcTable = Array.from({ length: 256 }, (_, i) => {
    for (let bit = 0; bit < 8; bit++) i = i & 1 ? (i >>> 1) ^ 0xedb88320 : i >>> 1;
    return i >>> 0;
});
function chunk(id, data) {
    const buffer = Buffer.alloc(data.length + 12);
    buffer.writeUInt32BE(data.length);
    buffer.write(id, 4);
    data.copy(buffer, 8);
    let crc = 0xffffffff;
    for (const byte of buffer.subarray(4, data.length + 8)) crc = (crc >>> 8) ^ crcTable[(crc ^ byte) & 255];
    buffer.writeUInt32BE((crc ^ 0xffffffff) >>> 0, data.length + 8);
    return buffer;
}
function save(name, width, height, pixel) {
    const header = Buffer.alloc(13);
    header.writeUInt32BE(width);
    header.writeUInt32BE(height, 4);
    header[8] = 8;
    header[9] = 6;
    const raw = Buffer.alloc((4 * width + 1) * height);
    for (let y = 0; y < height; y++) {
        const offset = y * (4 * width + 1);
        raw[offset] = 1;
        let previous = [0, 0, 0, 0];
        for (let x = 0; x < width; x++) {
            const c = pixel(x + .5, y + .5).map((p, i) => Math.round(i === 3 ? 255 * p : p));
            for (let i = 0; i < 4; i++) raw[offset + 1 + x * 4 + i] = (c[i] - previous[i]) & 255;
            previous = c;
        }
    }
    writeFileSync(join(output, name + '.png'), Buffer.concat([
        Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header),
        chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))
    ]));
}
const unit = x => Math.max(0, Math.min(1, x));
const smooth = value => {
    const t = unit(value);
    return t * t * (3 - 2 * t);
};
const lerp = (a, b, t) => a + (b - a) * t;
const tint = (a, b, t) => a.map((v, i) => lerp(v, b[i], unit(t)));
const blank = [0, 0, 0, 0];
function over(dst, color, opacity) {
    opacity = unit(opacity);
    if (opacity <= 0) return dst;
    const behind = dst[3] * (1 - opacity);
    const alpha = opacity + behind;
    return [(color[0] * opacity + dst[0] * behind) / alpha,
        (color[1] * opacity + dst[1] * behind) / alpha,
        (color[2] * opacity + dst[2] * behind) / alpha, alpha];
}

const positions = [];
for (let i = 0; i < route.length - 1; i++) {
    const a = route[i], b = route[i + 1], before = route[Math.max(0, i - 1)], after = route[Math.min(i + 2, route.length - 1)];
    const span = b.y - a.y;
    const dxA = (b.x - before.x) / (b.y - before.y) * span;
    const dxB = (after.x - a.x) / (after.y - a.y) * span;
    const intervals = Math.ceil(span / 3);
    for (let j = 0; j < intervals; j++) {
        const t = j / intervals, t2 = t * t, t3 = t2 * t;
        positions.push({
            y: a.y + span * t,
            x: (2*t3 - 3*t2 + 1)*a.x + (t3 - 2*t2 + t)*dxA + (-2*t3 + 3*t2)*b.x + (t3 - t2)*dxB,
            width: lerp(a.width, b.width, t)
        });
    }
}
positions.push(route.at(-1));

function pathSample(x, y) {
    let distanceSquared = Infinity, lateral = 0, radius = 0;
    let low = 0, high = positions.length;
    while (low < high) {
        const half = (low + high) >>> 1;
        if (positions[half].y < y - 65) low = half + 1;
        else high = half;
    }
    for (let i = Math.max(0, low - 1); i < positions.length - 1; i++) {
        const a = positions[i], b = positions[i + 1];
        if (a.y > y + 65) break;
        const dx = b.x - a.x, dy = b.y - a.y;
        const t = unit(((x-a.x)*dx + (y-a.y)*dy) / (dx*dx + dy*dy));
        const ox = x - (a.x + t * dx), oy = y - (a.y + t * dy);
        const d2 = ox*ox + oy*oy;
        if (d2 >= distanceSquared) continue;
        distanceSquared = d2;
        lateral = (ox*dy - oy*dx) / Math.hypot(dx, dy);
        radius = .5 * lerp(a.width, b.width, t);
    }
    const distance = Math.sqrt(distanceSquared);
    return { edge: radius - distance, u: radius ? lateral / radius : 0 };
}

save('MAP_FIXED_PATH_01', 941, 1672, (x, y) => {
    if (x < 300 || x > 715 || y < 400 || y > 1671) return blank;
    const far = unit((y - 438) / 1096);
    const shadow = pathSample(x - 3 - 3*far, y - 5 - 6*far).edge;
    const contact = pathSample(x - 1.8, y - 3.2 - 3.7*far).edge;
    const wall = pathSample(x - 1.1, y - 2.2 - 4*far);
    const cap = pathSample(x, y);
    let c = over(blank, [125, 57, 61], .18 * smooth((shadow + 13 + 3*far) / (16 + 3*far)));
    c = over(c, [139, 70, 63], .26 * smooth((contact + 5) / 7));
    c = over(c, tint([243, 183, 116], [199, 128, 91], .52 + wall.u * .31), unit(wall.edge + .55));
    const sideLight = unit(.43 - .32*cap.u + .13*far);
    const surface = tint([249, 208, 153], [255, 234, 189], sideLight);
    const rim = cap.u < 0 ? [255, 240, 199] : [246, 191, 130];
    const bevel = (1 - smooth(cap.edge / (3.4 + 2*far))) * .89;
    let diffuse = tint(surface, rim, bevel);
    const broad = Math.exp(-Math.pow((cap.u + .52) / .64, 2)) * (.14 + .07*far);
    diffuse = tint(diffuse, [255, 244, 211], broad);
    return over(c, diffuse, unit(cap.edge + .5));
});

function ellipse(x, y, cx, cy, rx, ry, tilt = 0) {
    const sy = y - cy - tilt * (x - cx);
    return Math.hypot((x-cx) / rx, sy / ry);
}
const palettes = [
    { name:'MAP_NODE_COMPLETED', side:[47,135,37], base:[30,98,48], rim:[109,202,87],
        light:[211,252,154], top:[125,205,84], shade:[58,163,61], seam:[53,142,51], glint:[246,255,217] },
    { name:'MAP_NODE_CURRENT', side:[245,159,8], base:[201,107,12], rim:[255,203,29],
        light:[255,252,173], top:[255,226,64], shade:[239,173,13], seam:[219,146,7], glint:[255,255,227] },
    { name:'MAP_NODE_LOCKED', side:[115,109,125], base:[77,69,91], rim:[158,153,172],
        light:[231,227,235], top:[183,177,193], shade:[132,127,148], seam:[106,100,124], glint:[255,249,255] }
];
for (const p of palettes) save(p.name, 396, 295, (x, y) => {
    const xx = (x - 198) / 177, left = unit(.69 - .40*xx);
    let c = blank;
    const ambient = ellipse(x, y, 210, 211, 174, 62, -.02);
    c = over(c, [99, 43, 58], .24 * Math.exp(-1.75*ambient*ambient) * smooth((1.27-ambient)/.23));
    const sink = ellipse(x, y, 203, 198, 169, 62, -.005);
    c = over(c, [97, 45, 57], .27 * smooth((1.14-sink)/.52));
    const yHull = Math.max(113, Math.min(151, y));
    const hull = ellipse(x, y, 198, yHull, 177, 95);
    const yDepth = smooth((y - 130) / 126);
    const side = tint(tint(p.base, p.side, .43 + .57*left), p.base, yDepth * .83);
    const bottomRim = .16 * Math.exp(-Math.pow((hull - .965) / .035, 2)) * (1-yDepth*.28);
    c = over(c, tint(side, p.rim, bottomRim), unit((1-hull)*93+.5));

    const top = ellipse(x, y, 198, 112, 177, 96);
    const yFront = unit((y - 16) / 202);
    const bevelLight = unit(.63 + .26*left - .5*yFront);
    const bevel = tint(p.rim, p.light, bevelLight);
    c = over(c, bevel, unit((1-top)*95+.55));
    const face = ellipse(x, y, 198, 109, 159, 81);
    c = over(c, p.seam, unit((1-face)*82+.6));
    const interior = ellipse(x, y, 198, 107, 153, 77);
    const key = smooth(.98 - .58*yFront - .22*xx);
    let glaze = tint(p.shade, p.top, key);
    const diffuse = ellipse(x, y, 139, 68, 162, 82, -.16);
    glaze = tint(glaze, p.light, .44 * Math.exp(-1.70*diffuse*diffuse));
    const frontEdge = unit((interior - .90) / .1) * smooth((y-112)/73);
    glaze = tint(glaze, p.rim, .34*frontEdge);
    c = over(c, glaze, unit((1-interior)*78+.45));
    const softGlint = ellipse(x, y, 114, 57, 36, 9, -.28);
    const sharpGlint = ellipse(x, y, 107, 57, 21, 5.6, -.30);
    const pin = ellipse(x, y, 143, 43, 8, 4.3, -.27);
    c = over(c, p.glint, .29*smooth((1.13-softGlint)/.5));
    c = over(c, p.glint, .80*smooth((1.10-sharpGlint)/.5));
    c = over(c, p.glint, .65*smooth((1.05-pin)/.45));
    return c;
});

save('MAP_CURRENT_GLOW', 440, 328, (x, y) => {
    const r = ellipse(x, y, 220, 163, 215, 143);
    let c = over(blank, [255, 233, 112], .48 * smooth((1 - r) / .29));
    const warm = Math.exp(-Math.pow((r-.74)/.105,2));
    const light = Math.exp(-Math.pow((r-.743)/.019,2));
    c = over(c, [255, 226, 80], .31 * warm);
    return over(c, [255, 251, 187], .83 * light);
});
