// Exact-build path rename for the binary-only Helios runtime.
const fs = require('fs');
const crypto = require('crypto');
const [input, output] = process.argv.slice(2);
if (!input || !output) throw new Error('Usage: node patch-runtime-path.js input.dll output.dll');
const dll = fs.readFileSync(input);
const hash = crypto.createHash('sha256').update(dll).digest('hex');
if (hash !== 'c3e8bf475fa141a626c7e562a344235709c04b1aa63c2906e4f5b5a8f086c2db')
  throw new Error('Unexpected input DLL; refusing to patch a different build.');
function replace(offset, oldText, newText, encoding) {
  const oldBytes = Buffer.from(oldText, encoding);
  const newBytes = Buffer.from(newText, encoding);
  if (oldBytes.length !== newBytes.length || !dll.subarray(offset, offset + oldBytes.length).equals(oldBytes))
    throw new Error(`Unexpected bytes at 0x${offset.toString(16)}`);
  newBytes.copy(dll, offset);
}
// FUN_1800a8bb0 constructs the LocalAppData root used by runtime files,
// including Bridge/Configuration/config-library.bridge and lifecycle logs.
replace(0x6ba0b0, 'HVHGOD', 'HELIOS', 'utf16le');
// FUN_1801655d0 builds the per-user Configuration/Identity/Offsets bridge
// below ProgramData. Configs are stored here, not below LocalAppData.
replace(0x6fef10, 'HVHGOD Secure Bridge', 'HELIOS Secure Bridge', 'utf16le');
// The sound picker help text contains a literal example path.
replace(0x860f8e, '%LOCALAPPDATA%/HVHGOD/CS2 Runtime/Sounds.',
  '%LOCALAPPDATA%/HELIOS/CS2 Runtime/Sounds.', 'ascii');
fs.writeFileSync(output, dll);
console.log('Runtime path renamed; SHA256 ' + crypto.createHash('sha256').update(dll).digest('hex'));
