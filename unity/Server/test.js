// End-to-end tests over real sockets:  node --test
'use strict';
const test = require('node:test');
const assert = require('assert');
const net = require('net');
const { startServer, MSG, MODE, PHASE, VERSION, frame } = require('./server');

function client(port, name, extra = {}) {
  return new Promise(resolve => {
    const socket = net.connect(port, '127.0.0.1');
    let buf = Buffer.alloc(0);
    const inbox = [], waiters = [];
    const pump = () => {
      for (let w = 0; w < waiters.length; w++) {
        const i = inbox.findIndex(waiters[w].match);
        if (i >= 0) { const m = inbox.splice(i, 1)[0]; waiters.splice(w--, 1)[0].done(m); }
      }
    };
    socket.on('data', d => {
      buf = Buffer.concat([buf, d]);
      while (buf.length >= 2 && buf.length >= 2 + buf.readUInt16LE(0)) {
        const len = buf.readUInt16LE(0), type = buf[2], body = buf.subarray(3, 2 + len);
        buf = buf.subarray(2 + len);
        let data = body;
        if (body.length && body[0] === 123) { try { data = JSON.parse(body); } catch {} }
        inbox.push({ type, data });
      }
      pump();
    });
    const c = {
      socket,
      send: (type, obj) => socket.write(frame(type, obj === undefined ? Buffer.alloc(0)
        : Buffer.isBuffer(obj) ? obj : Buffer.from(JSON.stringify(obj)))),
      wait: (type, pred = () => true) => new Promise((done, fail) => {
        const timer = setTimeout(() => fail(new Error('timeout waiting for message ' + type)), 3000);
        waiters.push({ match: m => m.type === type && pred(m.data), done: m => { clearTimeout(timer); done(m.data); } });
        pump();
      }),
    };
    socket.on('connect', async () => {
      c.send(MSG.HELLO, Object.assign({ version: VERSION, name, color: 1 }, extra));
      if (!extra.banned) c.id = (await c.wait(MSG.WELCOME)).id;
      resolve(c);
    });
  });
}

function pose(x) {
  const b = Buffer.alloc(84);
  // head, left hand, right hand positions
  for (const [i, v] of [[0, x], [1, 1], [7, x], [8, 1], [14, x], [15, 1]]) b.writeFloatLE(v, i * 4);
  return b;
}

async function setup(t, opts) {
  const server = startServer(Object.assign({ port: 0, countdownMs: 80, hideMs: 80, resultsMs: 200, tickMs: 10 }, opts));
  await new Promise(r => server.on('listening', r));
  const port = server.address().port;
  const all = [];
  t.after(() => { all.forEach(c => c.socket.destroy()); server.stop(); });
  return async (name, extra) => { const c = await client(port, name, extra); all.push(c); return c; };
}

test('room codes, join, state and voice relay, leave', async t => {
  const make = await setup(t);
  const a = await make('Ann'), b = await make('Bo<script>');
  a.send(MSG.CREATE, { map: 2, mode: 0, isPublic: false });
  const room = await a.wait(MSG.JOINED);
  assert.match(room.code, /^[A-Z]{4}$/);
  b.send(MSG.JOIN, { code: room.code.toLowerCase() });
  assert.strictEqual((await b.wait(MSG.JOINED)).players.length, 2);
  assert.strictEqual((await a.wait(MSG.PLAYER_JOIN)).name, 'Boscript');
  a.send(MSG.STATE, pose(3));
  const s = await b.wait(MSG.REMOTE_STATE);
  assert.strictEqual(s.readUInt16LE(0), a.id);
  assert.strictEqual(s.readFloatLE(2), 3);
  a.send(MSG.VOICE, Buffer.from([1, 2, 3]));
  assert.deepStrictEqual([...(await b.wait(MSG.REMOTE_VOICE)).subarray(2)], [1, 2, 3]);
  a.socket.destroy();
  assert.strictEqual((await b.wait(MSG.PLAYER_LEFT)).readUInt16LE(0), a.id);
  assert.strictEqual((await b.wait(MSG.MODE, m => m.host === b.id)).host, b.id);
});

test('private rooms are hidden; quick join finds public rooms', async t => {
  const make = await setup(t);
  const a = await make('A'), b = await make('B'), c = await make('C');
  a.send(MSG.CREATE, { isPublic: false });
  await a.wait(MSG.JOINED);
  b.send(MSG.LIST);
  assert.strictEqual((await b.wait(MSG.LIST_RESULT)).rooms.length, 0);
  b.send(MSG.QUICK, { map: -1, mode: -1 });
  const pub = await b.wait(MSG.JOINED);
  c.send(MSG.QUICK, { map: -1, mode: -1 });
  assert.strictEqual((await c.wait(MSG.JOINED)).code, pub.code);
  c.send(MSG.JOIN, { code: 'ZZZZ9' });
  assert.match((await c.wait(MSG.ERROR)).message, /No room/);
});

async function round(t, mode, players) {
  const make = await setup(t);
  const cs = [];
  for (let i = 0; i < players; i++) cs.push(await make('P' + i));
  cs[0].send(MSG.CREATE, { mode, isPublic: false });
  const { code } = await cs[0].wait(MSG.JOINED);
  for (const c of cs.slice(1)) { c.send(MSG.JOIN, { code }); await c.wait(MSG.JOINED); }
  cs.forEach((c, i) => c.send(MSG.STATE, pose(i * 20)));   // far apart
  cs[0].send(MSG.START);
  const m = await cs[0].wait(MSG.MODE, x => x.phase === PHASE.PLAYING);
  const itId = m.roles.find(r => r.role === 1).id;
  return { cs, it: cs.find(c => c.id === itId), others: cs.filter(c => c.id !== itId) };
}

test('tag passes "it" to the touched player', async t => {
  const { cs, it, others } = await round(t, MODE.TAG, 3);
  it.send(MSG.STATE, pose(100));
  others[0].send(MSG.STATE, pose(100));
  const m = await cs[0].wait(MSG.MODE, x => x.message.includes('tagged'));
  assert.deepStrictEqual(m.roles.filter(r => r.role === 1).map(r => r.id), [others[0].id]);
});

for (const [label, mode] of [['infection', MODE.INFECTION], ['hide and seek', MODE.HIDESEEK]]) {
  test(label + ' ends when everyone is caught, then resets', async t => {
    const { cs, it, others } = await round(t, mode, 2);
    it.send(MSG.STATE, pose(100));
    others[0].send(MSG.STATE, pose(100));
    await cs[0].wait(MSG.MODE, x => x.phase === PHASE.RESULTS);
    await cs[0].wait(MSG.MODE, x => x.phase === PHASE.WAITING);
  });
}

test('only the host can start or change the room', async t => {
  const make = await setup(t);
  const a = await make('A'), b = await make('B');
  a.send(MSG.CREATE, { mode: 1 });
  const { code } = await a.wait(MSG.JOINED);
  b.send(MSG.JOIN, { code });
  await b.wait(MSG.JOINED);
  b.send(MSG.START);
  assert.match((await b.wait(MSG.ERROR)).message, /host/);
  a.send(MSG.SET_MODE, { map: 4, mode: 4 });
  await b.wait(MSG.MODE, m => m.map === 4 && m.mode === 4);
  b.send(MSG.FINISH, { time: 42.5 });
  assert.strictEqual((await a.wait(MSG.BOARD, x => x.entries.length)).entries[0].time, 42.5);
});

test('garbage and oversized frames do not crash the server', async t => {
  const make = await setup(t);
  const a = await make('A');
  a.send(MSG.CREATE, Buffer.from('{nope'));
  assert.match((await a.wait(MSG.ERROR)).message, /Bad/);
  a.socket.write(Buffer.from([0xff, 0xff, 1]));
  await new Promise(r => a.socket.on('close', r));
  const b = await make('B');
  b.send(MSG.PING);
  await b.wait(MSG.PONG);
});

test('only the owner can kick or ban, and bans expire', async t => {
  const make = await setup(t, { ownerKey: '839201', banMs: 300 });
  const boss = await make('Boss', { ownerKey: '839201', device: 'boss' });
  const bob = await make('Bob', { device: 'bob' }), eve = await make('Eve', { device: 'eve', ownerKey: '000000' });
  boss.send(MSG.CREATE, {});
  const { code } = await boss.wait(MSG.JOINED);
  for (const c of [bob, eve]) { c.send(MSG.JOIN, { code }); await c.wait(MSG.JOINED); }
  eve.send(MSG.OWNER_ACTION, { target: bob.id, ban: true });
  assert.match((await eve.wait(MSG.ERROR)).message, /Owner only/);
  boss.send(MSG.OWNER_ACTION, { target: eve.id, ban: false });
  assert.match((await eve.wait(MSG.KICKED)).message, /kicked/);
  boss.send(MSG.OWNER_ACTION, { target: bob.id, ban: true });
  assert.match((await bob.wait(MSG.KICKED)).message, /banned/);
  const again = await make('Bob', { device: 'bob', banned: true });
  assert.match((await again.wait(MSG.KICKED)).message, /banned/);
  await new Promise(r => setTimeout(r, 350));
  await make('Bob', { device: 'bob' });
});

test('only the owner gets tags, ghost and invisible', async t => {
  const make = await setup(t, { ownerKey: '839201' });
  const fake = await make('TheOwner', { flags: 15 });
  fake.send(MSG.CREATE, {});
  const first = (await fake.wait(MSG.JOINED)).players[0];
  assert.deepStrictEqual([first.name, first.flags], ['Monkey', 0]);
  const { code } = { code: (await (async () => { fake.send(MSG.LEAVE); fake.send(MSG.CREATE, { mode: MODE.TAG }); return fake.wait(MSG.JOINED); })()).code };
  const boss = await make('Boss', { ownerKey: '839201', flags: 4 });
  boss.send(MSG.JOIN, { code });
  assert.strictEqual((await boss.wait(MSG.JOINED)).players.find(p => p.id === boss.id).flags, 4);
  boss.send(MSG.STATE, pose(1));
  boss.send(MSG.VOICE, Buffer.from([1]));
  fake.send(MSG.START);
  assert.match((await fake.wait(MSG.ERROR)).message, /2 players/);
  await assert.rejects(Promise.race([fake.wait(MSG.REMOTE_STATE), new Promise((_, no) => setTimeout(() => no(new Error('none')), 100))]), /none/);
});

test('only the owner can give Creator and Tester, never Owner', async t => {
  const make = await setup(t, { ownerKey: '839201' });
  const boss = await make('Boss', { ownerKey: '839201' });
  const pal = await make('Pal', { device: 'pal', flags: 31 });
  boss.send(MSG.CREATE, {});
  const { code } = await boss.wait(MSG.JOINED);
  pal.send(MSG.JOIN, { code });
  assert.strictEqual((await pal.wait(MSG.JOINED)).players.find(p => p.id === pal.id).flags, 0);
  pal.send(MSG.OWNER_ACTION, { target: pal.id, tag: 2 });
  assert.match((await pal.wait(MSG.ERROR)).message, /Owner only/);
  boss.send(MSG.OWNER_ACTION, { target: pal.id, tag: 1 });
  for (const [tag, flags] of [[16, 16], [2, 18], [16, 2]]) {
    boss.send(MSG.OWNER_ACTION, { target: pal.id, tag });
    await boss.wait(MSG.PLAYER_JOIN, p => p.id === pal.id && p.flags === flags);
  }
});

test('owner commands are checked by the server and work', async t => {
  const make = await setup(t, { ownerKey: '839201' });
  const boss = await make('Boss', { ownerKey: '839201', device: 'boss' });
  const pal = await make('Pal', { device: 'pal' });
  boss.send(MSG.CREATE, {});
  const { code } = await boss.wait(MSG.JOINED);
  pal.send(MSG.JOIN, { code });
  await pal.wait(MSG.JOINED);
  const cmd = async text => { boss.send(MSG.OWNER_CMD, { text }); return (await boss.wait(MSG.REPLY)).text; };
  const fx = (name, pred = () => true) => pal.wait(MSG.EFFECT, e => e.name === name && pred(e));

  pal.send(MSG.OWNER_CMD, { text: '/kick Boss' });
  assert.match((await pal.wait(MSG.ERROR)).message, /Owner only/);
  assert.match(await cmd('/kick Boss'), /owner/);
  assert.match(await cmd('/nonsense'), /Unknown/);
  assert.match(await cmd('/constructor'), /Unknown/);
  assert.match(await cmd('/speed Pal fast'), /number/);
  await cmd('/freeze pal'); await fx('me', e => e.frozen);
  await cmd('/unfreeze Pal'); await fx('me', e => !e.frozen);
  await cmd('/lowgravity'); await fx('room', e => e.gravity === 3);
  await cmd('/announce hello monkeys'); assert.strictEqual((await fx('announce')).text, 'hello monkeys');
  await cmd('/setcoins Pal 50'); assert.strictEqual((await fx('setcoins')).value, 50);
  await cmd('/givecosmetic Pal crown'); assert.strictEqual((await fx('givecosmetic')).text, '0:3');
  await cmd('/setmap lava'); await pal.wait(MSG.MODE, m => m.map === 3);
  boss.send(MSG.STATE, pose(5)); pal.send(MSG.STATE, pose(9));
  await boss.wait(MSG.REMOTE_STATE);
  await cmd('/bring Pal'); assert.ok(Math.abs((await fx('teleport')).x - 5.8) < 0.01);
  assert.match(await cmd('/players'), /Pal/);
  await cmd('/lockroom');
  const late = await make('Late');
  late.send(MSG.JOIN, { code });
  assert.match((await late.wait(MSG.ERROR)).message, /locked/);
  await cmd('/tempban Pal 5m'); await pal.wait(MSG.KICKED);
  const back = await make('Pal', { device: 'pal', banned: true });
  await back.wait(MSG.KICKED);
  assert.match(await cmd('/unban Pal'), /Unbanned/);
  await make('Pal', { device: 'pal' });
  assert.match(await cmd('/logs'), /tempban/);
});

test('meet the owner: arrival, queue, turns and mod limits', async t => {
  const make = await setup(t, { ownerKey: '839201' });
  const pal = await make('Pal', { device: 'pal' }), mo = await make('Mo', { device: 'mo' });
  pal.send(MSG.QUICK, { map: 5, mode: 0 });
  const { code } = await pal.wait(MSG.JOINED);
  mo.send(MSG.QUICK, { map: 5, mode: 0 });
  assert.strictEqual((await mo.wait(MSG.JOINED)).code, code);
  const boss = await make('Defied_Banana', { ownerKey: '839201', device: 'boss', flags: 1 });
  boss.send(MSG.JOIN, { code });
  await pal.wait(MSG.EFFECT, e => e.name === 'arrived');
  pal.send(MSG.QUEUE_SET, { join: true });
  await pal.wait(MSG.QUEUE, q => q.entries.length === 1);
  mo.send(MSG.QUEUE_SET, { join: true });
  const q = await mo.wait(MSG.QUEUE, x => x.entries.length === 2);
  assert.deepStrictEqual(q.entries.map(e => e.name), ['Pal', 'Mo']);
  const cmd = async (who, text) => { who.send(MSG.OWNER_CMD, { text }); return (await who.wait(MSG.REPLY)).text; };
  assert.match(await cmd(boss, '/nextplayer'), /Pal/);
  await pal.wait(MSG.EFFECT, e => e.name === 'yourturn');
  await mo.wait(MSG.QUEUE, x => x.current === pal.id && x.entries.length === 1);
  pal.send(MSG.OWNER_CMD, { text: '/nextplayer' });
  assert.match((await pal.wait(MSG.ERROR)).message, /Owner only/);
  boss.send(MSG.OWNER_ACTION, { target: mo.id, tag: 32 });
  await mo.wait(MSG.EFFECT, e => e.name === 'me' && e.mod);
  assert.match(await cmd(mo, '/nextplayer'), /Owner only/);
  assert.match(await cmd(mo, '/kick Defied_Banana'), /owner/);
  assert.match(await cmd(mo, '/tempban Pal 3d'), /up to 1d/);
  assert.match(await cmd(mo, '/kick Pal'), /Kicked/);
});

test('nobody else can use the owner name', async t => {
  const make = await setup(t);
  const a = await make('Defied_Banana');
  a.send(MSG.CREATE, {});
  assert.strictEqual((await a.wait(MSG.JOINED)).players[0].name, 'Monkey');
});

test('only the owner can wear owner cosmetics', () => {
  const { cleanProfile } = require('./server');
  const asked = { name: 'Pal', hat: 10, gear: 15, accessory: 2 };
  const pal = cleanProfile(asked, false);
  assert.deepStrictEqual([pal.hat, pal.gear, pal.accessory], [0, 0, 2]);
  const boss = cleanProfile(asked, true);
  assert.deepStrictEqual([boss.hat, boss.gear], [10, 15]);
  assert.strictEqual(cleanProfile({ hat: 9 }, false).hat, 9);   // shop hats still work
  assert.strictEqual(cleanProfile({ hat: 29 }, false).hat, 29); // and the newer ones after the owner hats
  const worn = cleanProfile({ back: 4, aura: 5, hands: 1, suit: 3, pet: 2 }, false);
  assert.deepStrictEqual([worn.back, worn.aura, worn.hands, worn.suit, worn.pet], [4, 5, 1, 3, 2]);
});

test('only the owner can hand out gift items and new tags', async t => {
  const make = await setup(t, { ownerKey: 'banana123' });
  const boss = await make('Boss', { ownerKey: 'banana123' });
  boss.send(MSG.CREATE, {});
  const { code } = await boss.wait(MSG.JOINED);
  const pal = await make('Pal', { device: 'pal-device', gifts: 15, flags: 448 });
  pal.send(MSG.JOIN, { code });
  const mine = (await pal.wait(MSG.JOINED)).players.find(p => p.id === pal.id);
  assert.deepStrictEqual([mine.gifts, mine.flags], [0, 0]);      // cannot give them to yourself
  pal.send(MSG.OWNER_ACTION, { target: pal.id, tag: 1024 });
  assert.match((await pal.wait(MSG.ERROR)).message, /Owner only/);

  boss.send(MSG.OWNER_ACTION, { target: pal.id, tag: 4 << 10 });  // the cat
  await pal.wait(MSG.EFFECT, e => e.name === 'me' && e.gifts === 4);
  boss.send(MSG.OWNER_ACTION, { target: pal.id, tag: 64 });       // co-owner is only a label
  await pal.wait(MSG.PLAYER_JOIN, p => p.id === pal.id && p.flags === 64 && p.gifts === 4);
  pal.send(MSG.OWNER_CMD, { text: '/players' });
  assert.match((await pal.wait(MSG.ERROR, e => /only/i.test(e.message))).message, /Owner only/);

  pal.send(MSG.PROFILE, { name: 'Pal', giftsOff: 4, gifts: 15 });  // taking it off
  await boss.wait(MSG.PLAYER_JOIN, p => p.id === pal.id && p.gifts === 0 && p.granted === 4);
});
