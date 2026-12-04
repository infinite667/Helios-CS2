// Exact-build patch for the supplied DLL's menu title and fallback icon monogram.
// This does not change feature code, settings, or the internal menu palette.
const fs = require('fs');
const crypto = require('crypto');
const input = process.argv[2];
const output = process.argv[3];
if (!input || !output) throw new Error('Usage: node patch-menu-brand.js input.dll output.dll');
const bytes = fs.readFileSync(input);
const expectedHash = '9b1751bba23409ef9eb9c90416adc62c7a9ceb55154f662749debffec24ae108';
const actualHash = crypto.createHash('sha256').update(bytes).digest('hex');
if (actualHash !== expectedHash) throw new Error('Source DLL hash differs from the inspected t1.zip payload. No patch applied.');

const titleOffset = 0x828580;
const oldTitle = Buffer.from('HVHGODS\0', 'ascii');
if (!bytes.subarray(titleOffset, titleOffset + oldTitle.length).equals(oldTitle)) throw new Error('Menu title bytes differ.');
if (0x47fa6e + 4 + bytes.readInt32LE(0x47ee6e) !== 0x829f80) throw new Error('Title renderer reference differs.');

const iconOffset = 0x7d340c;
if (!bytes.subarray(iconOffset, iconOffset + 11).equals(Buffer.from('H\0\0\0HVHGOD\0', 'ascii'))) throw new Error('Menu monogram bytes differ.');
if (0x47f98c + 4 + bytes.readInt32LE(0x47ed8c) !== 0x7d4e0c) throw new Error('Icon renderer reference differs.');

Buffer.from('HELIOS\0\0', 'ascii').copy(bytes, titleOffset);
bytes[iconOffset] = 'H'.charCodeAt(0);
fs.writeFileSync(output, bytes);
console.log('Patched menu title and icon monogram at 0x828580 and 0x7d340c.');
console.log('Output SHA256 ' + crypto.createHash('sha256').update(bytes).digest('hex'));
