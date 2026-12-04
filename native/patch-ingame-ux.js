// Exact-build in-game presentation and CFG-create patch for the Helios payload.
// Input must be the verified scrubbed DLL from the previous release.
const fs = require('fs');
const crypto = require('crypto');

const input = process.argv[2];
const output = process.argv[3];
if (!input || !output) throw new Error('Usage: node patch-ingame-ux.js input.dll output.dll');
const bytes = fs.readFileSync(input);
const sourceHash = '816082e7761a7ad7af79690b9382ad29a1715998662d6a19faec5902d305d3ac';
const actual = crypto.createHash('sha256').update(bytes).digest('hex');
if (actual !== sourceHash) throw new Error('The supplied DLL differs from the inspected Helios build.');

const pe = bytes.readUInt32LE(0x3c);
const sectionCount = bytes.readUInt16LE(pe + 6);
const sectionBase = pe + 24 + bytes.readUInt16LE(pe + 20);
function fileOffset(rva) {
  for (let n = 0; n < sectionCount; n++) {
    const s = sectionBase + n * 40;
    const va = bytes.readUInt32LE(s + 12);
    const length = Math.max(bytes.readUInt32LE(s + 8), bytes.readUInt32LE(s + 16));
    if (rva >= va && rva < va + length) return bytes.readUInt32LE(s + 20) + rva - va;
  }
  throw new Error(`Unmapped RVA 0x${rva.toString(16)}`);
}
function code(rva, oldHex, newHex) {
  const off = fileOffset(rva);
  const before = Buffer.from(oldHex, 'hex');
  const after = Buffer.from(newHex, 'hex');
  if (before.length !== after.length || !bytes.subarray(off, off + before.length).equals(before))
    throw new Error(`Code bytes differ at RVA 0x${rva.toString(16)}`);
  after.copy(bytes, off);
}
function literal(off, oldText, newText) {
  const before = Buffer.from(oldText, 'utf8');
  const after = Buffer.from(newText.padEnd(oldText.length, ' '), 'utf8');
  if (before.length !== after.length || !bytes.subarray(off, off + before.length).equals(before))
    throw new Error(`String differs at file offset 0x${off.toString(16)}`);
  if (bytes[off + before.length] !== 0) throw new Error(`String boundary differs at 0x${off.toString(16)}`);
  after.copy(bytes, off);
}

// The account fallback uses the shared "player" literal, which is also a config
// key. Redirect only this LEA to the existing HELIOS title string (six bytes).
const accountLea = fileOffset(0x0e3e4a);
if (!bytes.subarray(accountLea, accountLea + 3).equals(Buffer.from('488d15', 'hex')) ||
    0x0e3e51 + bytes.readInt32LE(accountLea + 3) !== 0x6ff010)
  throw new Error('Account fallback reference differs.');
bytes.writeInt32LE(0x829f80 - 0x0e3e51, accountLea + 3);
if (bytes.toString('ascii', 0x828580, 0x828586) !== 'HELIOS') throw new Error('Helios title is missing.');

// Create adds the CFG to the library. These two calls also mark it as loaded.
// The explicit Load path, FUN_18016b2c0, remains unchanged.
code(0x16c562, 'e8c973faff', '9090909090');
code(0x16c580, 'e8ab73faff', '9090909090');

// Visible HUD/menu labels. Keep internal protocol IDs, paths and feature keys.
literal(0x7d3410, 'HVHGOD', 'HELIOS');
literal(0x7fed90, 'HvH Gods', 'Helios  ');
literal(0x7fec98, '[HVHGOD]', '[HELIOS]');
literal(0x826330, '[HVHGOD] | ', '[HELIOS] | ');
literal(0x81cfd8, 'hvhgod', 'helios');
literal(0x85de10,
  'Material and tint for the visible player model. Uses the HVHGODS material catalog.',
  'Material and tint for the visible player model. Uses the HELIOS material catalog.');
literal(0x85e300,
  'Selects a material from HVHGODS, including Liquid, Metallic, Matte, Glow and the other existing materials.',
  'Selects a material from HELIOS, including Liquid, Metallic, Matte, Glow and the other existing materials.');
literal(0x85ec00,
  'Shares your HVHGODS badge and saved cosmetics. Other synced players can see your equipped custom model; its required assets transfer into a managed cache.',
  'Shares your HELIOS badge and saved cosmetics. Other synced players can see your equipped custom model; its required assets transfer into a managed cache.');
literal(0x862490,
  "Suppresses the game's native console messages while allowing HVHGODS event messages through.",
  "Suppresses the game's native console messages while allowing HELIOS event messages through.");
literal(0x867b30,
  "Hide the game's native console messages. HVHGODS event messages still pass through.",
  "Hide the game's native console messages. HELIOS event messages still pass through.");

fs.writeFileSync(output, bytes);
console.log('Patched Helios display strings, account fallback, and CFG create state.');
console.log('SHA256 ' + crypto.createHash('sha256').update(bytes).digest('hex'));
