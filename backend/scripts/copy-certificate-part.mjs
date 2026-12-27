// Owner-operated macOS helper. Never prints PFX bytes or Base64 to stdout.
import { readFileSync } from 'node:fs'
import { spawnSync } from 'node:child_process'

const [file, action] = process.argv.slice(2)
const size = 1500 // Multiple of four, short enough for constrained configuration inputs.
if (!file || !/^(count|0|[1-9][0-9]*)$/.test(action ?? '')) {
  console.error('Usage: node copy-certificate-part.mjs <private-pfx-file> <count|zero-based-part>')
  process.exit(1)
}

let bytes
try { bytes = readFileSync(file) } catch {
  console.error('Cannot read the private PFX file.')
  process.exit(1)
}
if (!bytes.length) {
  console.error('The PFX file is empty.')
  process.exit(1)
}
const encoded = bytes.toString('base64')
bytes.fill(0)
const count = Math.ceil(encoded.length / size)
if (action === 'count') {
  console.log(`Certificate requires ${count} environment variables, indexed 0 through ${count - 1}.`)
  console.log(`PFX size: ${Buffer.byteLength(encoded, 'base64')} bytes; Base64 length: ${encoded.length} characters.`)
} else {
  const i = Number(action)
  if (!Number.isSafeInteger(i) || i < 0 || i >= count) {
    console.error(`Part index must be between 0 and ${count - 1}.`)
    process.exit(1)
  }
  const part = encoded.slice(i * size, (i + 1) * size)
  const result = spawnSync('pbcopy', [], { input: part, stdio: ['pipe', 'ignore', 'ignore'] })
  if (result.status !== 0 || result.error) {
    console.error('Unable to copy certificate part to the macOS clipboard.')
    process.exit(1)
  }
  console.log(`Copied part ${i} of ${count} to the clipboard. Paste it into DataProtection__CertificateBase64Parts__${i}.`)
}
