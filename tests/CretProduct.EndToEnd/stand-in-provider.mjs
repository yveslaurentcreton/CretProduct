// Speaks the Responses API and answers with laptops and a game that do not exist, to try CretProduct without a paid
// provider:
//
//   node tests/CretProduct.EndToEnd/stand-in-provider.mjs
//
// Then add a provider with the address http://127.0.0.1:18099/v1 and any key.
//
// It knows the laptops 9520000123451, 9520000999995 and 9520000777777, and the game 9520000555559 when its type is given.
// That barcode stands on a German and a French version, SLES-99001 and SLES-99002. DELAY sets the milliseconds per
// search, HOST the address to listen on.
import { createServer } from 'node:http';
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
const products = {
  '9520000123451': { name: 'Contoso Book 17', model: 'Book 17', pn: 'CB17-512', ean: '9520000123451', n: 1 },
  '9520000999995': { name: 'Contoso Slate 14 Pro', model: 'Slate 14 Pro', pn: 'CS14P-1T', ean: '9520000999995', n: 2 },
  '9520000777777': { name: 'Contoso Air 13', model: 'Air 13', pn: 'CA13-256', ean: '9520000777777', n: 3 },
};
const games = ['German', 'French'].map((language, index) => ({ language, name: 'Sky Harbour', model: 'Sky Harbour', pn: `SLES-9900${index + 1}`, ean: '9520000555559' }));
const gameSpecs = Object.fromEntries(Object.entries({ platform: 'PlayStation 2', region: 'PAL', edition: 'Limited Edition', boxLanguage: 'German', ageRating: 'USK 12', genre: 'Action-adventure', developer: 'Contoso Studio', publisher: 'Contoso Games', releaseDate: '2003-05-02' }).map(([key, value]) => [key, [{ value, sources: [2, 3] }]]));
const maker = (p) => `https://contoso.example/${p.pn.toLowerCase()}`;
const shop = (p) => `https://northwind.example/p/${p.pn.toLowerCase()}`;
const db = (p) => `https://specs.example/contoso/${p.pn.toLowerCase()}`;
const src = (id, url, kind, title, codes) => ({ id, url, title, kind, codes });
const specs = (p) => {
  const v = (value, sources, unit) => ({ value, ...(unit ? { unit } : {}), sources });
  const pick = (...o) => o[p.n - 1];
  return {
    processor: [v(pick('Intel® Core™ i5-1334U', 'AMD Ryzen AI 7 350', 'Contoso C4'), [1, 2])],
    processorCores: [v(pick(10, 8, 10), [1, 3])],
    memory: [v(pick(16, 32, 16), [1, 2, 3], 'GB')],
    memoryType: [v(pick('DDR4', 'LPDDR5X', 'LPDDR5X'), pick([1, 3], [2, 3], [3]))],
    storage: [v(pick(512, 1, 256), [1, 2], pick('GB', 'TB', 'GB'))],
    storageType: [v('SSD', [1]), v('NVMe SSD', [2, 3])],
    screenSize: [v(pick(43.9, 14, 13.6), [1], pick('cm', 'inch', 'inch')), ...(p.n === 1 ? [v(17.3, [2, 3], 'inch')] : [])],
    resolution: [v(pick('1920 x 1080', '2880 x 1800', '2560 x 1664'), [1, 2])],
    panelType: [v(pick('IPS', 'OLED', 'IPS'), [1]), ...(p.n === 1 ? [v('LCD', [2])] : [])],
    brightness: [v(pick(300, 500, 500), pick([1], [1, 2], [1]), 'nits')],
    refreshRate: p.n === 3 ? [] : [v(pick(60, 120), [1, 2])],
    touchscreen: [v(pick(false, true, false), [2, 3])],
    graphics: [v(pick('Intel UHD Graphics', 'AMD Radeon 860M', 'Contoso C4 10-core GPU'), [1, 2])],
    wifi: [v(pick('Wi-Fi 5', 'Wi-Fi 7', 'Wi-Fi 6E'), [1, 2]), ...(p.n === 1 ? [v('Wi-Fi 6E', [3])] : [])],
    bluetooth: [v(pick('4.2', '5.4', '5.3'), [1, 2]), ...(p.n === 1 ? [v('5.3', [3])] : [])],
    usbAPorts: [v(pick(2, 1, 0), [1, 2])],
    usbCPorts: [v(pick(1, 2, 2), [1]), ...(p.n === 1 ? [v(2, [2])] : [v(2, [2])])],
    thunderboltPorts: [v(pick(0, 0, 2), [1])],
    hdmiPorts: [v(pick(1, 1, 0), [1, 2])],
    hdmiVersion: p.n === 3 ? [] : [v(pick('1.4', '2.1'), [1])],
    usbCVideo: [v(pick(false, true, true), [1])],
    ethernetPorts: [v(0, [1])],
    audioJack: [v(true, [1, 2])],
    cardReader: [v('None', [1])],
    keyboardLayout: [v('AZERTY', [2, 3])],
    keyboardLanguage: [v(pick('Belgian', 'Belgian', 'French'), [2])],
    numericKeypad: [v(pick(true, false, false), [1])],
    batteryEnergy: [v(pick(41, 70, 53.8), [1, 3], 'Wh')],
    webcam: [v(pick(720, 5, 12), [1], pick('p', 'MP', 'MP'))],
    weight: [v(pick(2.07, 1390, 1.24), [1], pick('kg', 'g', 'kg')), ...(p.n === 1 ? [v(2.1, [2], 'kg')] : [])],
    operatingSystem: [v(pick('Windows 11 Home', 'Windows 11 Pro', 'macOS'), [1, 2])],
    warranty: [v(1, [1], 'years'), ...(p.n === 1 ? [v(24, [2], 'months')] : [])],
    color: [v(pick('Natural silver', 'Graphite', 'Midnight'), [1]), v(pick('Silver', 'Graphite', 'Midnight'), [2])],
  };
};
createServer(async (request, response) => {
  let body = '';
  for await (const chunk of request) body += chunk;
  const asked = JSON.parse(body);
  const name = asked.text.format.name;
  const input = JSON.stringify(asked.input);
  const isGame = 'platform' in (asked.text.format.schema.properties.attributes?.properties ?? {});
  const candidates = isGame ? games : Object.values(products);
  const found = candidates.find((p) => input.toLowerCase().includes(p.pn.toLowerCase())) ?? candidates.find((p) => input.includes(p.ean) || input.includes(p.name));
  const severalMatches = isGame && !!found && !input.includes(found.pn);
  const versions = severalMatches ? games.map((p) => ({ name: p.language, partNumber: p.pn, ean: p.ean })) : [];
  response.writeHead(200, { 'Content-Type': 'text/event-stream' });
  const send = (data) => response.write(`event: ${data.type}\ndata: ${JSON.stringify(data)}\n\n`);
  send({ type: 'response.created' });
  const urls = found ? [maker(found), shop(found), db(found)] : [];
  for (let i = 0; i < (name === 'identify' ? 2 : 4); i++) {
    await wait(Number(process.env.DELAY ?? 700));
    send({ type: 'response.output_item.done', item: { type: 'web_search_call', status: 'completed', action: { type: 'search', sources: urls.map((url) => ({ type: 'url', url })) } } });
  }
  const pages = found ? [
    src(1, maker(found), 'other', `${found.name} specifications`, [found.pn]),
    src(2, shop(found), 'shop', `${found.name} ${found.pn} - Northwind`, [found.pn, found.ean]),
    src(3, db(found), 'database', `${found.name} | Specs`, [found.ean]),
  ] : [];
  const identified = { found: !!found, severalMatches, versions, product: found ? { type: 'laptop', name: found.name, brand: 'Contoso', model: found.model, partNumber: found.pn, eans: [found.ean] } : { type: 'general', name: '', brand: '', model: '', partNumber: '', eans: [] }, sources: pages };
  const attributes = isGame ? gameSpecs : found && specs(found);
  const answers = { identify: identified, answer: { ...identified, attributes: attributes ?? {} }, specify: { sources: pages, attributes }, look: { pictures: [] } };
  const answer = answers[name] ?? { organisation: 'Sample', address: 'https://standards.example' };
  send({ type: 'response.output_item.done', item: { type: 'message', role: 'assistant', content: [{ type: 'output_text', text: JSON.stringify(answer), annotations: [] }] } });
  send({ type: 'response.completed', response: { status: 'completed', output: [], usage: { input_tokens: 31234, output_tokens: 1534 } } });
  response.end();
}).listen(18099, process.env.HOST ?? '127.0.0.1', () => console.log('The stand-in provider listens on port 18099.'));
