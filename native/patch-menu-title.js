// Patch only the fallback menu title string referenced by FUN_18047f690.
// The exact source DLL hash, bytes, and xref guard prevent accidental edits to another build.
const fs = require('fs');
const crypto = require('crypto');
const input = process.argv[2];
const output = process.argv[3];
if (!input || !output) throw new Error('Usage: node patch-menu-title.js input.dll output.dll');
const bytes = fs.readFileSync(input);
const originalHash = '9b1751bba23409ef9eb9c90416adc62c7a9ceb55154f662749debffec24ae108';
const hash = crypto.createHash('sha256').update(bytes).digest('hex');
if (hash !== originalHash) throw new Error('Source DLL hash differs from the inspected t1.zip payload. No patch applied.');
const offset = 0x828580;
const before = Buffer.from('HVHGODS\0', 'ascii');
const after = Buffer.from('HELIOS\0\0', 'ascii');
if (!bytes.subarray(offset, offset + before.length).equals(before)) throw new Error('Menu title bytes differ. No patch applied.');
// RIP-relative lea in the decompiled menu renderer resolves to the string RVA 0x829f80.
const xref = bytes.readInt32LE(0x47ee6e);
if (0x47fa6e + 4 + xref !== 0x829f80) throw new Error('Menu renderer reference differs. No patch applied.');
after.copy(bytes, offset);
fs.writeFileSync(output, bytes);
console.log('Patched only menu title bytes at 0x' + offset.toString(16));
console.log('Output SHA256 ' + crypto.createHash('sha256').update(bytes).digest('hex'));
