// Branchbound game server: rooms, lobbies, state + voice relay, authoritative game modes.
// No dependencies. Run:  node server.js   (PORT env var, default 7777)
'use strict';
const net = require('net');
const fs = require('fs');
const crypto = require('crypto');
const createCommands = require('./commands');
const BAN_MS = 3 * 24 * 60 * 60 * 1000;

const VERSION = 1;
const MSG = {
  HELLO: 1, WELCOME: 2, CREATE: 3, JOIN: 4, QUICK: 5, LIST: 6, LIST_RESULT: 7, JOINED: 8,
  PLAYER_JOIN: 9, PLAYER_LEFT: 10, STATE: 11, REMOTE_STATE: 12, VOICE: 13, REMOTE_VOICE: 14,
  LEAVE: 15, PROFILE: 16, ERROR: 17, MODE: 18, SET_MODE: 19, START: 20, PING: 21, PONG: 22,
  FINISH: 23, BOARD: 24,
  OWNER_AUTH: 25, OWNER_OK: 26, OWNER_ACTION: 27, KICKED: 28,
  OWNER_CMD: 29, REPLY: 30, EFFECT: 31, QUEUE_SET: 32, QUEUE: 33,
};
const MODE = { CASUAL: 0, TAG: 1, INFECTION: 2, HIDESEEK: 3, PARKOUR: 4 };
const PHASE = { WAITING: 0, COUNTDOWN: 1, PLAYING: 2, RESULTS: 3 };
const MAPS = 7;
const MEET = 5;                  // the Meet the Owner area (holds more players, casual only)
const MEET_PLAYERS = 20;
const MAX_PLAYERS = 10;
const STATE_BYTES = 21 * 4;       // head pos+rot, left hand pos+rot, right hand pos+rot
const MAX_FRAME = 4096;
const TAG_RADIUS = 0.6;
const TAG_COOLDOWN_MS = 2500;
const FLAG = { OWNER_TAG: 1, CREATOR_TAG: 2, INVISIBLE: 4, GHOST: 8, TESTER: 16, MOD: 32, CO_OWNER: 64, APE: 128, MODELER: 256 };   // labels only, except MOD
const GIFT_SHIFT = 10, ALL_GIFTS = 15;   // gift items: sword 1, beanie 2, cat 4, gummy bear 8
const hidden = c => (c.profile.flags & (FLAG.INVISIBLE | FLAG.GHOST)) !== 0;   // sits out of tag games
const CODE_CHARS = 'ABCDEFGHJKLMNPQRSTUVWXYZ';

function frame(type, payload = Buffer.alloc(0)) {
  const out = Buffer.alloc(3 + payload.length);
  out.writeUInt16LE(payload.length + 1, 0);
  out.writeUInt8(type, 2);
  payload.copy(out, 3);
  return out;
}
const json = (type, obj) => frame(type, Buffer.from(JSON.stringify(obj), 'utf8'));

const OWNER_HAT = 10, LAST_OWNER_HAT = 12;   // these hats are owner only
const clampInt = (v, lo, hi, dflt) =>
  Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.trunc(v))) : dflt;

function cleanProfile(p, owner) {
  let name = String(p.name || 'Monkey').replace(/[^A-Za-z0-9 _-]/g, '').slice(0, 14) || 'Monkey';
  if (!owner && /[o0]wn[e3]r|cr[e3]at[o0]r|t[e3]st[e3]r|d[e3]f[i1][e3]d/i.test(name)) name = 'Monkey';   // no impersonating
  return {
    name,
    flags: owner ? clampInt(p.flags, 0, 511, 0) : 0,
    gifts: owner ? clampInt(p.gifts, 0, ALL_GIFTS, 0) : 0,              // others only get what they were given
    granted: 0,
    color: clampInt(p.color, 0, 63, 0),
    hat: !owner && p.hat >= OWNER_HAT && p.hat <= LAST_OWNER_HAT ? 0 : clampInt(p.hat, 0, 63, 0),   // owner hats
    gear: owner ? clampInt(p.gear, 0, 15, 0) : 0,                       // wings, badge, auras
    glasses: clampInt(p.glasses, 0, 63, 0),
    accessory: clampInt(p.accessory, 0, 63, 0),
    buddy: p.buddy === true,
    back: clampInt(p.back, 0, 63, 0),
    aura: clampInt(p.aura, 0, 63, 0),
    hands: clampInt(p.hands, 0, 63, 0),
    suit: clampInt(p.suit, 0, 63, 0),
    pet: clampInt(p.pet, 0, 63, 0),
  };
}

function startServer(opts = {}) {
  const cfg = Object.assign({ port: 7777, countdownMs: 5000, hideMs: 30000, resultsMs: 8000, tickMs: 50,
    ownerKey: process.env.OWNER_KEY || '', bansFile: null, tagsFile: null, configFile: null, logFile: null, banMs: BAN_MS }, opts);
  // Each ban is { device, ip, name, until }.
  let bans = [];
  if (cfg.bansFile && fs.existsSync(cfg.bansFile)) bans = JSON.parse(fs.readFileSync(cfg.bansFile, 'utf8'));
  const saveBans = () => { if (cfg.bansFile) fs.writeFileSync(cfg.bansFile, JSON.stringify(bans)); };
  const activeBan = (device, ip) => bans.find(b => b.until > Date.now() && ((device && b.device === device) || b.ip === ip));
  // Tags and gifts the owner has given out: { deviceId: bits }. The Owner tag can never be given.
  const GIVABLE = FLAG.CREATOR_TAG | FLAG.TESTER | FLAG.MOD | FLAG.CO_OWNER | FLAG.APE | FLAG.MODELER;
  const LABELS = { [FLAG.CREATOR_TAG]: 'Creator tag', [FLAG.TESTER]: 'Tester tag', [FLAG.MOD]: 'Mod tag', [FLAG.CO_OWNER]: 'Co-Owner tag',
    [FLAG.APE]: 'Absolute Ape tag', [FLAG.MODELER]: 'Modeler tag', [1 << GIFT_SHIFT]: 'Wind Sword', [2 << GIFT_SHIFT]: 'Ape Beanie',
    [4 << GIFT_SHIFT]: 'Shoulder Cat', [8 << GIFT_SHIFT]: 'Gummy Bear' };
  let grants = {};
  if (cfg.tagsFile && fs.existsSync(cfg.tagsFile)) grants = JSON.parse(fs.readFileSync(cfg.tagsFile, 'utf8'));
  const granted = c => (c.device && Object.hasOwn(grants, c.device) ? grants[c.device] : 0);
  function applyGrants(c, profile) {
    profile.flags = (profile.flags & ~GIVABLE) | (granted(c) & GIVABLE);
    profile.granted = (granted(c) >> GIFT_SHIFT) & ALL_GIFTS;
    profile.gifts = profile.granted & ~c.giftsOff;
  }
  function profileFor(c, o) {
    const profile = cleanProfile(o, c.owner);
    profile.scale = c.scale;   // only commands change size
    c.giftsOff = clampInt(o.giftsOff, 0, ALL_GIFTS, 0);
    if (!c.owner) applyGrants(c, profile);
    return profile;
  }
  const muted = new Set();
  let config = null;   // defaults for new rooms, from /saveconfig
  if (cfg.configFile && fs.existsSync(cfg.configFile)) config = JSON.parse(fs.readFileSync(cfg.configFile, 'utf8'));
  const isMod = c => !!c.device && Object.hasOwn(grants, c.device) && (grants[c.device] & FLAG.MOD) !== 0;
  const failures = new Map();   // ip -> wrong owner codes (cleared every 10 minutes)

  function isOwnerKey(c, key) {
    if (cfg.ownerKey.length < 6 || typeof key !== 'string' || !key || (failures.get(c.ip) || 0) >= 5) return false;
    const hash = s => crypto.createHash('sha256').update(s).digest();
    const ok = crypto.timingSafeEqual(hash(key), hash(cfg.ownerKey));
    if (!ok) failures.set(c.ip, (failures.get(c.ip) || 0) + 1);
    return ok;
  }

  function remove(target, message) {
    send(target, json(MSG.KICKED, { message }));
    leave(target);
    target.profile = null;
    target.socket.end();
  }
  const rooms = new Map();
  const clients = new Set();
  let nextId = 1;

  const send = (c, buf) => {
    // Drop data for badly lagging clients instead of buffering without limit.
    if (!c.socket.destroyed && c.socket.writableLength < 256 * 1024) c.socket.write(buf);
  };
  const broadcast = (room, buf, except) => {
    for (const p of room.players.values()) if (p !== except) send(p, buf);
  };
  const info = c => Object.assign({ id: c.id }, c.profile);
  const error = (c, message) => send(c, json(MSG.ERROR, { message }));

  function newCode() {
    let code;
    do {
      code = '';
      for (let i = 0; i < 4; i++) code += CODE_CHARS[Math.floor(Math.random() * CODE_CHARS.length)];
    } while (rooms.has(code));
    return code;
  }

  function createRoom(c, o) {
    leave(c);
    const room = {
      code: newCode(),
      map: clampInt(o.map, 0, MAPS - 1, 0),
      mode: clampInt(o.map, 0, MAPS - 1, 0) === MEET ? MODE.CASUAL : clampInt(o.mode, 0, 4, 0),
      isPublic: !!o.isPublic,
      roundSeconds: clampInt(o.roundSeconds, 30, 600, 180),
      players: new Map(),
      host: c.id,
      phase: PHASE.WAITING,
      phaseEnd: 0,
      roles: new Map(),
      immune: new Map(),
      times: [],
      message: '',
      locked: false,
      queue: [], current: 0, qa: false,
      fx: Object.assign({ gravity: 0, time: 1, rainbow: false, disco: false }, config && config.fx),
    };
    rooms.set(room.code, room);
    join(c, room);
  }

  function join(c, room) {
    if (c.room === room) return;
    if (room.players.size >= capacity(room) && !c.owner) return error(c, 'Room is full');
    if (room.locked && !c.owner) return error(c, 'That room is locked');
    leave(c);
    c.room = room;
    c.state = null;
    room.players.set(c.id, c);
    // Late joiners: hunters in infection/hide-and-seek, runners in tag.
    if (!hidden(c) && (room.phase === PHASE.PLAYING || room.phase === PHASE.COUNTDOWN)) {
      room.roles.set(c.id, room.mode === MODE.INFECTION || room.mode === MODE.HIDESEEK ? 1 : 0);
    }
    send(c, json(MSG.JOINED, {
      code: room.code, map: room.map, mode: room.mode, isPublic: room.isPublic,
      host: room.host, players: [...room.players.values()].map(info),
    }));
    broadcast(room, json(MSG.PLAYER_JOIN, info(c)), c);
    sendMode(room);
    sendBoard(room);
    sendRoomFx(c);
    sendMe(c);
    sendQueue(room);
    announceOwner(c);
  }

  function leave(c) {
    const room = c.room;
    if (!room) return;
    c.room = null;
    room.players.delete(c.id);
    room.roles.delete(c.id);
    room.immune.delete(c.id);
    c.announced = false;
    room.queue = room.queue.filter(id => id !== c.id);
    if (room.current === c.id) room.current = 0;
    if (room.players.size === 0) { rooms.delete(room.code); return; }
    if (room.host === c.id) room.host = room.players.keys().next().value;
    const b = Buffer.alloc(2);
    b.writeUInt16LE(c.id);
    broadcast(room, frame(MSG.PLAYER_LEFT, b));
    checkRound(room, c.id);
    sendMode(room);
    sendQueue(room);
  }

  function sendMode(room) {
    broadcast(room, json(MSG.MODE, {
      mode: room.mode, map: room.map, phase: room.phase, host: room.host,
      timeLeft: room.phaseEnd ? Math.max(0, (room.phaseEnd - Date.now()) / 1000) : 0,
      message: room.message,
      roles: [...room.roles].map(([id, role]) => ({ id, role })),
    }));
  }
  const sendBoard = room => broadcast(room, json(MSG.BOARD, { entries: room.times.slice(0, 5) }));

  const isRoundMode = m => m === MODE.TAG || m === MODE.INFECTION || m === MODE.HIDESEEK;
  const nameOf = (room, id) => (room.players.get(id) || { profile: { name: '?' } }).profile.name;
  const withRole = (room, r) => [...room.roles].filter(([, role]) => role === r).map(([id]) => id);

  const activeIds = room => [...room.players.values()].filter(p => !hidden(p)).map(p => p.id);

  function pickRandom(room) {
    const ids = activeIds(room);
    return ids[Math.floor(Math.random() * ids.length)];
  }

  function startRound(room) {
    if (!isRoundMode(room.mode) || activeIds(room).length < 2) return;
    room.roles.clear();
    room.immune.clear();
    for (const id of activeIds(room)) room.roles.set(id, 0);
    const it = pickRandom(room);
    room.roles.set(it, 1);
    room.phase = PHASE.COUNTDOWN;
    room.phaseEnd = Date.now() + (room.mode === MODE.HIDESEEK ? cfg.hideMs : cfg.countdownMs);
    room.message = room.mode === MODE.HIDESEEK
      ? `${nameOf(room, it)} is seeking. HIDE!`
      : `${nameOf(room, it)} is ${room.mode === MODE.TAG ? 'IT' : 'infected'}!`;
    sendMode(room);
  }

  function finishRound(room, message) {
    room.phase = PHASE.RESULTS;
    room.phaseEnd = Date.now() + cfg.resultsMs;
    room.message = message;
    sendMode(room);
  }

  // Called after a tag or a departure to keep the round valid.
  function checkRound(room, leftId) {
    if (room.phase !== PHASE.PLAYING && room.phase !== PHASE.COUNTDOWN) return;
    if (activeIds(room).length < 2) {
      room.phase = PHASE.WAITING; room.phaseEnd = 0; room.roles.clear();
      room.message = 'Waiting for players';
      return;
    }
    if (withRole(room, 1).length === 0) {
      const id = pickRandom(room);
      room.roles.set(id, 1);
      room.message = `${nameOf(room, id)} is now it!`;
    }
    if (room.mode !== MODE.TAG && withRole(room, 0).length === 0) {
      finishRound(room, room.mode === MODE.INFECTION ? 'Everyone is infected!' : 'Everyone was found!');
    }
  }

  const vec = (buf, floatIndex) => [
    buf.readFloatLE(floatIndex * 4), buf.readFloatLE(floatIndex * 4 + 4), buf.readFloatLE(floatIndex * 4 + 8)];
  const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

  function touches(attacker, victim) {
    const head = vec(victim.state, 0);
    const body = [head[0], head[1] - 0.35, head[2]];
    return [7, 14].some(i => {
      const hand = vec(attacker.state, i);
      return dist(hand, head) < TAG_RADIUS || dist(hand, body) < TAG_RADIUS;
    });
  }

  function detectTags(room, now) {
    const hunters = withRole(room, 1);      // snapshot: a new tag counts from next tick
    let changed = false;
    for (const hid of hunters) {
      const h = room.players.get(hid);
      if (!h || !h.state || (room.immune.get(hid) || 0) > now) continue;
      for (const [vid, v] of room.players) {
        if (room.roles.get(vid) !== 0 || !v.state || v.god || (room.immune.get(vid) || 0) > now) continue;
        if (!touches(h, v)) continue;
        room.roles.set(vid, 1);
        if (room.mode === MODE.TAG) {
          room.roles.set(hid, 0);
          room.immune.set(hid, now + TAG_COOLDOWN_MS);   // no instant tag-backs
        }
        room.immune.set(vid, now + TAG_COOLDOWN_MS);
        room.message = `${h.profile.name} tagged ${v.profile.name}`;
        changed = true;
        break;
      }
    }
    if (changed) { checkRound(room); sendMode(room); }
  }

  function tick() {
    const now = Date.now();
    for (const room of rooms.values()) {
      if (room.phase === PHASE.COUNTDOWN && now >= room.phaseEnd) {
        room.phase = PHASE.PLAYING;
        room.phaseEnd = now + room.roundSeconds * 1000;
        room.message = 'GO!';
        sendMode(room);
      } else if (room.phase === PHASE.PLAYING) {
        detectTags(room, now);
        if (room.phase === PHASE.PLAYING && now >= room.phaseEnd) {
          const free = withRole(room, 0).map(id => nameOf(room, id));
          finishRound(room, room.mode === MODE.TAG
            ? `Time! ${withRole(room, 1).map(id => nameOf(room, id)).join(', ')} was left it`
            : `Survivors win: ${free.join(', ')}`);
        }
      } else if (room.phase === PHASE.RESULTS && now >= room.phaseEnd) {
        room.phase = PHASE.WAITING; room.phaseEnd = 0; room.roles.clear(); room.message = '';
        sendMode(room);
      }
    }
  }

  function setRoom(room, map, mode) {
    room.map = clampInt(map, 0, MAPS - 1, room.map);
    room.mode = room.map === MEET ? MODE.CASUAL : clampInt(mode, 0, 4, room.mode);
    room.phase = PHASE.WAITING; room.phaseEnd = 0; room.roles.clear(); room.times = []; room.message = '';
    sendBoard(room);
    sendMode(room);
    for (const p of room.players.values()) announceOwner(p);
  }

  const capacity = room => (room.map === MEET ? MEET_PLAYERS : MAX_PLAYERS);

  function sendQueue(room) {
    const entry = id => ({ id, name: nameOf(room, id) });
    broadcast(room, json(MSG.QUEUE, {
      entries: room.queue.map(entry), current: room.current,
      currentName: room.current ? nameOf(room, room.current) : '', qa: room.qa,
    }));
  }

  // Fires once per visit, and never while the owner is undercover.
  function announceOwner(c) {
    const room = c.room;
    if (!room || room.map !== MEET || !c.owner || c.announced || hidden(c) || !(c.profile.flags & FLAG.OWNER_TAG)) return;
    c.announced = true;
    for (const p of room.players.values()) effect(p, { name: 'arrived' });
  }

  const effect = (c, e) => send(c, json(MSG.EFFECT, e));
  const sendRoomFx = c => c.room && effect(c, Object.assign({ name: 'room' }, c.room.fx));
  const sendMe = c => effect(c, { name: 'me', frozen: c.frozen, speed: c.speed, scale: c.scale, god: c.god, mod: isMod(c), gifts: c.owner ? 0 : (granted(c) >> GIFT_SHIFT) & ALL_GIFTS });

  const run = createCommands({
    cfg, rooms, clients, muted, isMod, sendQueue, MEET, effect, sendRoomFx, sendMe, remove, setRoom,
    cleanName: (name, owner) => cleanProfile({ name }, owner).name,
    refreshProfile: c => {
      c.profile.scale = c.scale;
      if (c.room) broadcast(c.room, json(MSG.PLAYER_JOIN, info(c)), c);
    },
    addBan: (t, until) => {
      bans = bans.filter(b => b.until > Date.now());
      bans.push({ device: t.device, ip: t.ip, name: t.profile.name, until });
      saveBans();
    },
    unban: name => {
      const before = bans.length;
      bans = bans.filter(b => b.name.toLowerCase() !== name);
      saveBans();
      return before - bans.length;
    },
    banCount: () => bans.filter(b => b.until > Date.now()).length,
    saveConfig: value => {
      config = value && JSON.parse(JSON.stringify(value));
      if (!cfg.configFile) return;
      if (config) fs.writeFileSync(cfg.configFile, JSON.stringify(config));
      else fs.rmSync(cfg.configFile, { force: true });
    },
    shutdown: () => { server.stop(); if (cfg.onShutdown) cfg.onShutdown(); },
    restart: () => { for (const c of clients) c.socket.destroy(); rooms.clear(); muted.clear(); },
  });

  function handle(c, type, body) {
    if (type === MSG.STATE) {
      if (!c.room || body.length !== STATE_BYTES) return;
      for (let i = 0; i < body.length; i += 4) if (!Number.isFinite(body.readFloatLE(i))) return;
      if (c.frozen && c.state && Date.now() > c.moveUntil) return;   // frozen players cannot move for others
      c.state = Buffer.from(body);
      if (c.profile.flags & FLAG.INVISIBLE) return;
      const out = Buffer.alloc(2 + STATE_BYTES);
      out.writeUInt16LE(c.id, 0);
      body.copy(out, 2);
      return broadcast(c.room, frame(MSG.REMOTE_STATE, out), c);
    }
    if (type === MSG.VOICE) {
      if (!c.room || body.length > 1600 || (c.profile.flags & FLAG.INVISIBLE) || muted.has(c.device || c.ip)) return;
      const out = Buffer.alloc(2 + body.length);
      out.writeUInt16LE(c.id, 0);
      body.copy(out, 2);
      return broadcast(c.room, frame(MSG.REMOTE_VOICE, out), c);
    }
    if (type === MSG.PING) return send(c, frame(MSG.PONG));

    let o = {};
    if (body.length) {
      try { o = JSON.parse(body.toString('utf8')); } catch { return error(c, 'Bad message'); }
      if (!o || typeof o !== 'object') return;
    }
    if (type === MSG.HELLO) {
      if (o.version !== VERSION) { error(c, 'Please update the game'); return c.socket.end(); }
      c.device = String(o.device || '').slice(0, 64);
      c.owner = isOwnerKey(c, o.ownerKey);
      const ban = !c.owner && activeBan(c.device, c.ip);
      if (ban) {
        const hours = Math.ceil((ban.until - Date.now()) / 3600000);
        send(c, json(MSG.KICKED, { message: `You are banned for ${hours} more hours` }));
        return c.socket.end();
      }
      c.profile = profileFor(c, o);
      send(c, json(MSG.WELCOME, { id: c.id }));
      return send(c, json(MSG.OWNER_OK, { ok: c.owner }));
    }
    if (!c.profile) return error(c, 'Say hello first');
    const room = c.room;
    switch (type) {
      case MSG.OWNER_AUTH:
        c.owner = isOwnerKey(c, o.key);
        return send(c, json(MSG.OWNER_OK, { ok: c.owner }));
      case MSG.QUEUE_SET: {
        if (!room || room.map !== MEET || c.owner) return;
        const at = room.queue.indexOf(c.id);
        if (o.join && at < 0 && room.current !== c.id) room.queue.push(c.id);
        else if (!o.join) {
          if (at >= 0) room.queue.splice(at, 1);
          if (room.current === c.id) room.current = 0;
        }
        return sendQueue(room);
      }
      case MSG.OWNER_CMD:
        if (!c.owner && !isMod(c)) return error(c, 'Owner only');
        return send(c, json(MSG.REPLY, { text: run(c, String(o.text || '').slice(0, 120)).slice(0, 700) }));
      case MSG.OWNER_ACTION: {
        if (!c.owner) return error(c, 'Owner only');
        if (o.unbanAll) { bans = []; saveBans(); return error(c, 'All bans cleared'); }
        const target = room && room.players.get(o.target);
        if (!target || target.owner) return;
        const name = target.profile.name;
        if (o.tag) {                          // give the tag or gift, or take it back
          if (!Object.hasOwn(LABELS, o.tag) || !target.device) return;
          const bits = granted(target) ^ o.tag;
          grants = { ...grants, [target.device]: bits };
          if (cfg.tagsFile) fs.writeFileSync(cfg.tagsFile, JSON.stringify(grants));
          applyGrants(target, target.profile);
          broadcast(room, json(MSG.PLAYER_JOIN, info(target)));
          const given = (bits & o.tag) !== 0;
          sendMe(target);
          error(target, given ? `You got the ${LABELS[o.tag]}!` : `Your ${LABELS[o.tag]} was removed`);
          return error(c, `${given ? 'Gave' : 'Removed'} ${LABELS[o.tag]}: ${name}`);
        }
        if (o.ban) {
          bans = bans.filter(b => b.until > Date.now());
          bans.push({ device: target.device, ip: target.ip, name, until: Date.now() + cfg.banMs });
          saveBans();
        }
        remove(target, o.ban ? 'You were banned for 3 days' : 'You were kicked');
        return error(c, `${o.ban ? 'Banned' : 'Kicked'} ${name}`);
      }
      case MSG.CREATE: return createRoom(c, o);
      case MSG.JOIN: {
        const target = rooms.get(String(o.code || '').toUpperCase());
        return target ? join(c, target) : error(c, 'No room with that code');
      }
      case MSG.QUICK: {
        const found = [...rooms.values()].find(r => r.isPublic && r !== room && !r.locked && r.players.size < capacity(r) && (o.map >= 0 || r.map !== MEET) &&
          (o.map < 0 || r.map === o.map) && (o.mode < 0 || r.mode === o.mode));
        return found ? join(c, found)
          : createRoom(c, {
            map: o.map >= 0 ? o.map : config ? config.map : 0,
            mode: o.mode >= 0 ? o.mode : config ? config.mode : 0, isPublic: true,
          });
      }
      case MSG.LIST:
        return send(c, json(MSG.LIST_RESULT, {
          rooms: [...rooms.values()].filter(r => r.isPublic).slice(0, 6)
            .map(r => ({ code: r.code, map: r.map, mode: r.mode, players: r.players.size })),
        }));
      case MSG.LEAVE: return leave(c);
      case MSG.PROFILE:
        c.profile = profileFor(c, o);
        if (room) {
          broadcast(room, json(MSG.PLAYER_JOIN, info(c)), c);
          if (hidden(c) && room.roles.delete(c.id)) { checkRound(room); sendMode(room); }
          announceOwner(c);
        }
        return;
      case MSG.SET_MODE:
        if (!room || room.host !== c.id) return error(c, 'Only the host can change that');
        return setRoom(room, o.map, o.mode);
      case MSG.START:
        if (!room || room.host !== c.id) return error(c, 'Only the host can start');
        if (activeIds(room).length < 2) return error(c, 'Need at least 2 players');
        if (room.phase === PHASE.WAITING) startRound(room);
        return;
      case MSG.FINISH:
        if (!room || room.mode !== MODE.PARKOUR || !(o.time > 3 && o.time < 3600)) return;
        room.times.push({ name: c.profile.name, time: o.time });
        room.times.sort((a, b) => a.time - b.time);
        room.times.length = Math.min(room.times.length, 20);
        return sendBoard(room);
    }
  }

  const server = net.createServer(socket => {
    socket.setNoDelay(true);
    const c = { id: nextId++ & 0xffff, ip: socket.remoteAddress, device: '', owner: false, frozen: false, god: false, speed: 1, scale: 100, announced: false, moveUntil: 0, socket, room: null, profile: null, state: null, buf: Buffer.alloc(0), count: 0 };
    clients.add(c);
    socket.setTimeout(15000, () => socket.destroy());
    socket.on('data', data => {
      c.buf = Buffer.concat([c.buf, data]);
      while (c.buf.length >= 2) {
        const len = c.buf.readUInt16LE(0);
        if (len < 1 || len > MAX_FRAME || ++c.count > 400) return socket.destroy();  // abuse guard
        if (c.buf.length < 2 + len) break;
        const type = c.buf.readUInt8(2);
        const body = c.buf.subarray(3, 2 + len);
        c.buf = c.buf.subarray(2 + len);
        try { handle(c, type, body); } catch (e) { console.error('handler error', e); }
      }
    });
    const gone = () => { if (clients.delete(c)) leave(c); };
    socket.on('close', gone);
    socket.on('error', gone);
  });

  const ticker = setInterval(tick, cfg.tickMs);
  const limiter = setInterval(() => { for (const c of clients) c.count = 0; }, 1000);
  const forgive = setInterval(() => failures.clear(), 10 * 60 * 1000);
  server.on('close', () => { clearInterval(ticker); clearInterval(limiter); clearInterval(forgive); });
  server.run = line => run(null, line);
  server.stop = () => { for (const c of clients) c.socket.destroy(); server.close(); };
  server.listen(cfg.port);
  return server;
}

// The owner code is made on your computer the first time the server starts, so it is never inside the game.
function ownerCode(file) {
  if (process.env.OWNER_KEY) return process.env.OWNER_KEY;
  if (!fs.existsSync(file)) fs.writeFileSync(file, String(crypto.randomInt(1e9, 1e10)), { mode: 0o600 });
  return fs.readFileSync(file, 'utf8').trim();
}

module.exports = { cleanProfile, startServer, ownerCode, MSG, MODE, PHASE, VERSION, FLAG, frame };

if (require.main === module) {
  const port = Number(process.env.PORT) || 7777;
  const path = require('path');
  const ownerKey = ownerCode(path.join(__dirname, 'owner-code.txt'));
  const stdin = require('readline').createInterface({ input: process.stdin });
  const server = startServer({ port, ownerKey, onShutdown: () => stdin.close(),
    configFile: path.join(__dirname, 'config.json'), logFile: path.join(__dirname, 'moderation.log'), tagsFile: path.join(__dirname, 'tags.json'), bansFile: path.join(__dirname, 'bans.json') }).on('listening', () => {
    console.log(`Branchbound server on TCP ${port}`);
    console.log(`Your secret owner code: ${ownerKey}  (do not share it)`);
    console.log('You can also type commands here, for example /players');
  });
  stdin.on('line', line => line.trim() && console.log(server.run(line)));
}
