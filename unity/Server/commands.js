// Owner chat-style commands. The caller has already proved it is the owner (or is the server terminal).
'use strict';
const fs = require('fs');

const MAPS = ['forest', 'city', 'mountain', 'lava', 'space', 'paradise', 'beach'];
const MOD_COMMANDS = ['help', 'players', 'kick', 'tempban', 'mute', 'unmute', 'freeze', 'unfreeze', 'respawn'];
const MODES = ['casual', 'tag', 'infection', 'hideseek', 'parkour'];
const COLORS = ['cocoa', 'honey', 'ink', 'cloud', 'berry', 'sky', 'moss', 'tangerine', 'grape', 'rose', 'gold'];
const COSMETICS = {   // name -> "category:item", matching the shop in the game
  cap: '0:1', tophat: '0:2', crown: '0:3', party: '0:4', leaf: '0:5', horns: '0:6', videocap: '0:7', musiccap: '0:8', headphones: '0:9', creatorbanana: '2:6', goldenbanana: '2:7', bananabadge: '2:5',
  goldencrown: '0:3', partyhat: '0:4', demonhorns: '0:6', bananahat: '0:13', cowboyhat: '0:14',
  sharkhat: '0:15', angelhalo: '0:16', bananaheadphones: '0:17', wizardhat: '0:18', vikinghelmet: '0:19',
  piratehat: '0:20', santahat: '0:21', froghat: '0:22', catears: '0:23', duckhat: '0:24',
  firecrown: '0:25', icecrown: '0:26', galaxyhelmet: '0:27', diamondcrown: '0:28', bananakingcrown: '0:29',
  pixelglasses: '1:4', heartglasses: '1:5', xrayglasses: '1:6', bananamustache: '1:7', gasmask: '1:8',
  glowingeyes: '1:9', goldenwings: '3:1', demonwings: '3:2', angelwings: '3:3', jetpack: '3:4',
  rocketbackpack: '3:5', bananabackpack: '3:6', minimonkeybackpack: '3:7', butterflywings: '3:8', monkeytail: '3:9',
  lightningaura: '4:1', rainbowaura: '4:2', fireaura: '4:3', iceaura: '4:4', galaxyaura: '4:5',
  glowingsword: '5:1', goldengloves: '5:2', boxinggloves: '5:3', goldenbananasuit: '6:1', diamondbody: '6:2',
  invisiblecloak: '6:3', floatingbanana: '7:1', miniufo: '7:2', dragoncompanion: '7:3',
  businesssuit: '6:4',
  minerhat: '0:30',
  capybaraplush: '7:4', capybara: '7:4',
  round: '1:1', shades: '1:2', visor: '1:3',
  bowtie: '2:1', scarf: '2:2', backpack: '2:3', bananacharm: '2:4',
};
const FOREVER = 8.64e15;

const num = (text, lo, hi) => {
  const v = Number(text);
  if (!text || !Number.isFinite(v)) throw new Error('Give a number');
  return Math.min(hi, Math.max(lo, v));
};
const duration = text => {
  const m = /^(\d+)([mhd]?)$/i.exec(text || '');
  if (!m || !+m[1]) throw new Error('Time looks like 30m, 2h or 3d');
  return +m[1] * { m: 60e3, h: 3600e3, d: 86400e3, '': 60e3 }[m[2].toLowerCase()];
};
const pick = (list, word, what) => {
  const i = list.indexOf(String(word || '').toLowerCase());
  if (i < 0) throw new Error(`${what}: ${list.join(', ')}`);
  return i;
};

module.exports = function createCommands(api) {
  const logs = [];
  const log = line => {
    const entry = `${new Date().toISOString()} ${line}`;
    logs.push(entry);
    if (logs.length > 200) logs.shift();
    if (api.cfg.logFile) fs.appendFile(api.cfg.logFile, entry + '\n', () => {});
  };

  const everyone = () => [...api.clients].filter(c => c.profile);
  function find(word) {
    if (!word) throw new Error('Which player?');
    const w = word.toLowerCase();
    if (/^#\d+$/.test(w)) {
      const byId = everyone().find(c => c.id === +w.slice(1));
      if (byId) return byId;
    }
    let found = everyone().filter(c => c.profile.name.toLowerCase() === w);
    if (!found.length) found = everyone().filter(c => c.profile.name.toLowerCase().startsWith(w));
    if (found.length !== 1) throw new Error(found.length ? `Several match, use #id: ${found.map(c => '#' + c.id).join(' ')}` : `No player "${word}"`);
    return found[0];
  }
  let actingMod = false;
  const victim = word => {
    const t = find(word);
    if (t.owner) throw new Error('You cannot do that to the owner');
    if (actingMod && api.isMod(t)) throw new Error('You cannot do that to another mod');
    return t;
  };
  const myRoom = actor => {
    if (!actor || !actor.room) throw new Error('Join a room first');
    return actor.room;
  };
  const me = actor => {
    if (!actor) throw new Error('Only works in the game');
    return actor;
  };
  const position = c => {
    if (!c.state) throw new Error('No position for that player yet');
    return { x: c.state.readFloatLE(0), y: c.state.readFloatLE(4), z: c.state.readFloatLE(8) };
  };
  function teleport(who, to) {
    if (who.room !== to.room) throw new Error('You must be in the same room');
    const p = position(to);
    who.moveUntil = Date.now() + 800;
    api.effect(who, { name: 'teleport', x: p.x + 0.8, y: p.y + 0.3, z: p.z });
  }
  const roomFx = (actor, change) => {
    const room = myRoom(actor);
    Object.assign(room.fx, change);
    for (const p of room.players.values()) api.sendRoomFx(p);
  };
  const roomShot = (actor, effect) => {
    for (const p of myRoom(actor).players.values()) api.effect(p, effect);
  };
  const meetRoom = actor => {
    const room = myRoom(actor);
    if (room.map !== api.MEET) throw new Error('Go to Meet the Owner first');
    return room;
  };
  const meeting = (actor, text) => {
    meetRoom(actor);
    roomShot(actor, { name: 'announce', text });
    return 'Announced';
  };
  const changed = t => {          // tell the room and the player about a new look or state
    api.refreshProfile(t);
    api.sendMe(t);
  };
  const size = (actor, word, value) => {
    const t = find(word || me(actor).profile.name);
    t.scale = t.scale === value ? 100 : value;
    changed(t);
    return `${t.profile.name} is ${t.scale === 100 ? 'normal size' : value > 100 ? 'giant' : 'tiny'}`;
  };
  const toggleSelf = (actor, what) => {
    api.effect(me(actor), { name: 'toggle', text: what });
    return `Toggled ${what}`;
  };
  function ban(t, until) {
    api.addBan(t, until);
    api.remove(t, until === FOREVER ? 'You were permanently banned' : 'You were temporarily banned');
  }

  const commands = {
    help: a => (a && !a.owner ? MOD_COMMANDS : Object.keys(commands)).join(' '),
    // ---- meet the owner ----
    welcome: a => meeting(a, 'Welcome to Banana Tagers, everyone!'),
    photo: a => { roomShot(meetRoom(a) && a, { name: 'photo' }); return 'Photo countdown started'; },
    qa: a => {
      const room = meetRoom(a);
      room.qa = !room.qa;
      api.sendQueue(room);
      meeting(a, room.qa ? 'Q&A is open! Join the queue to ask a question.' : 'Q&A is now closed.');
      return `Q&A ${room.qa ? 'on' : 'off'}`;
    },
    nextplayer: a => {
      const room = meetRoom(a);
      room.current = room.queue.shift() || 0;
      api.sendQueue(room);
      if (!room.current) return 'The queue is empty';
      const p = room.players.get(room.current);
      api.effect(p, { name: 'yourturn' });
      return `Now meeting ${p.profile.name}`;
    },
    endmeeting: a => {
      const room = meetRoom(a);
      room.queue = []; room.current = 0; room.qa = false;
      api.sendQueue(room);
      return meeting(a, 'The meeting is ending soon. Thank you for coming!');
    },
    // ---- players ----
    kick: (a, [who]) => { const t = victim(who), n = t.profile.name; api.remove(t, 'You were kicked'); return `Kicked ${n}`; },
    ban: (a, [who]) => { const t = victim(who), n = t.profile.name; ban(t, FOREVER); return `Banned ${n} permanently`; },
    tempban: (a, [who, time]) => {
      const t = victim(who), n = t.profile.name;
      if (actingMod && duration(time) > 86400e3) throw new Error('Mods can ban for up to 1d');
      ban(t, Date.now() + duration(time)); return `Banned ${n} for ${time}`; },
    unban: (a, [who]) => {
      const count = api.unban(String(who || '').toLowerCase());
      if (!count) throw new Error('No ban with that name');
      return `Unbanned ${who}`;
    },
    freeze: (a, [who]) => { const t = victim(who); t.frozen = true; api.sendMe(t); return `Froze ${t.profile.name}`; },
    unfreeze: (a, [who]) => { const t = victim(who); t.frozen = false; api.sendMe(t); return `Unfroze ${t.profile.name}`; },
    goto: (a, [who]) => { const t = find(who); teleport(me(a), t); return `Going to ${t.profile.name}`; },
    teleport: (a, args) => commands.goto(a, args),
    bring: (a, [who]) => { const t = find(who); teleport(t, me(a)); return `Brought ${t.profile.name}`; },
    respawn: (a, [who]) => { const t = actingMod ? victim(who) : find(who); t.moveUntil = Date.now() + 800; api.effect(t, { name: 'respawn' }); return `Respawned ${t.profile.name}`; },
    mute: (a, [who]) => { const t = victim(who); api.muted.add(t.device || t.ip); return `Muted ${t.profile.name}`; },
    unmute: (a, [who]) => { const t = victim(who); api.muted.delete(t.device || t.ip); return `Unmuted ${t.profile.name}`; },
    blind: (a, [who]) => { const t = victim(who); api.effect(t, { name: 'blind', value: 8 }); return `Blinded ${t.profile.name} for 8s`; },
    invisible: a => toggleSelf(a, 'invisible'),
    speed: (a, [who, amount]) => {
      const t = find(who);
      t.speed = num(amount, 0.25, 3);
      api.sendMe(t);
      return `${t.profile.name} speed x${t.speed}`;
    },
    // ---- game ----
    announce: (a, args) => {
      const text = args.join(' ').slice(0, 80);
      if (!text) throw new Error('Say what?');
      for (const c of everyone()) api.effect(c, { name: 'announce', text });
      return 'Announced';
    },
    shutdown: () => { setTimeout(api.shutdown, 100); return 'Server shutting down'; },
    restart: () => { setTimeout(api.restart, 100); return 'Server restarting: everyone will be disconnected'; },
    lockroom: a => { myRoom(a).locked = true; return 'Room locked'; },
    unlockroom: a => { myRoom(a).locked = false; return 'Room unlocked'; },
    setgamemode: (a, [mode]) => { const r = myRoom(a); api.setRoom(r, r.map, pick(MODES, mode, 'Modes')); return `Mode: ${mode}`; },
    setmap: (a, [map]) => { const r = myRoom(a); api.setRoom(r, pick(MAPS, map, 'Maps'), r.mode); return `Map: ${map}`; },
    clearroom: a => {
      const others = [...myRoom(a).players.values()].filter(p => !p.owner);
      others.forEach(p => api.remove(p, 'The room was cleared'));
      return `Removed ${others.length}`;
    },
    setgravity: (a, [v]) => { const g = num(v, 0.5, 30); roomFx(a, { gravity: g }); return `Gravity ${g}`; },
    timescale: (a, [v]) => { const s = num(v, 0.25, 2); roomFx(a, { time: s }); return `Game speed x${s}`; },
    // ---- fun ----
    rainbananas: a => { roomShot(a, { name: 'bananas' }); return 'Bananas!'; },
    confetti: a => { roomShot(a, { name: 'confetti' }); return 'Confetti!'; },
    lowgravity: a => { const on = myRoom(a).fx.gravity !== 3; roomFx(a, { gravity: on ? 3 : 0 }); return `Low gravity ${on ? 'on' : 'off'}`; },
    highgravity: a => { const on = myRoom(a).fx.gravity !== 18; roomFx(a, { gravity: on ? 18 : 0 }); return `High gravity ${on ? 'on' : 'off'}`; },
    giant: (a, [who]) => size(a, who, 200),
    tiny: (a, [who]) => size(a, who, 50),
    rainbow: a => { const on = !myRoom(a).fx.rainbow; roomFx(a, { rainbow: on }); return `Rainbow ${on ? 'on' : 'off'}`; },
    disco: a => { const on = !myRoom(a).fx.disco; roomFx(a, { disco: on }); return `Disco ${on ? 'on' : 'off'}`; },
    launch: (a, [who]) => { const t = find(who); t.moveUntil = Date.now() + 2000; api.effect(t, { name: 'launch' }); return `Launched ${t.profile.name}`; },
    explode: (a, [who]) => { const t = find(who); roomShot(a, Object.assign({ name: 'explode' }, position(t))); return `Boom (harmless): ${t.profile.name}`; },
    // ---- owner only ----
    godmode: a => { const c = me(a); c.god = !c.god; api.sendMe(c); return `God mode ${c.god ? 'on' : 'off'}`; },
    noclip: a => toggleSelf(a, 'noclip'),
    fly: a => toggleSelf(a, 'fly'),
    givecoins: (a, [who, amount]) => { const t = find(who), n = Math.trunc(num(amount, 1, 999999)); api.effect(t, { name: 'givecoins', value: n }); return `Gave ${n} coins to ${t.profile.name}`; },
    setcoins: (a, [who, amount]) => { const t = find(who), n = Math.trunc(num(amount, 0, 999999)); api.effect(t, { name: 'setcoins', value: n }); return `${t.profile.name} now has ${n} coins`; },
    givecosmetic: (a, [who, item]) => cosmetic(who, item, 'give'),
    removecosmetic: (a, [who, item]) => cosmetic(who, item, 'remove'),
    setname: (a, [who, name]) => {
      const t = find(who), old = t.profile.name;
      if (!name) throw new Error('New name?');
      api.effect(t, { name: 'setname', text: api.cleanName(name, t.owner) });
      return `Renaming ${old}`;
    },
    setcolor: (a, [who, color]) => {
      const t = find(who), i = pick(COLORS, color, 'Colors');
      api.effect(t, { name: 'setcolor', value: i });
      return `Recolored ${t.profile.name}`;
    },
    ownerjoin: a => { api.effect(me(a), { name: 'ownerroom' }); return 'Entering the owner room'; },
    // ---- admin ----
    players: () => everyone().map(c => `#${c.id} ${c.profile.name} ${c.room ? c.room.code : '-'}`).join('\n') || 'Nobody online',
    serverinfo: () => `Players ${everyone().length}  Rooms ${api.rooms.size}\nUp ${Math.floor(process.uptime() / 60)} min  Bans ${api.banCount()}`,
    logs: () => logs.slice(-8).map(l => l.slice(11, 19) + l.slice(24)).join('\n') || 'No logs yet',
    saveconfig: a => { const r = myRoom(a); api.saveConfig({ map: r.map, mode: r.mode, fx: r.fx }); return 'Saved as the default for new rooms'; },
    resetserver: () => { api.saveConfig(null); return 'Server settings reset (bans and tags kept)'; },
  };

  function cosmetic(who, item, action) {
    const t = find(who), key = COSMETICS[String(item || '').toLowerCase()];
    if (!key) throw new Error('Items: ' + Object.keys(COSMETICS).join(' '));
    api.effect(t, { name: action + 'cosmetic', text: key });
    return `${action === 'give' ? 'Gave' : 'Removed'} ${item}: ${t.profile.name}`;
  }

  return function run(actor, line) {
    const [word = '', ...args] = String(line).trim().replace(/^\//, '').split(/\s+/);
    const name = word.toLowerCase();
    if (!Object.hasOwn(commands, name)) return 'Unknown command. Try /help';
    actingMod = !!actor && !actor.owner;
    if (actingMod) {
      if (!MOD_COMMANDS.includes(name)) return 'Owner only';
      const t = args[0];
      if (t) {   // mods only moderate people in their own room
        try { if (find(t).room !== actor.room) return 'That player is not in your room'; } catch (e) { return e.message; }
      }
    }
    try {
      const reply = commands[name](actor, args);
      if (!['help', 'players', 'logs', 'serverinfo'].includes(name)) log(`${actor ? actor.profile.name : 'terminal'}: /${name} ${args.join(' ')}`);
      return reply;
    } catch (e) {
      return e.message;
    }
  };
};
