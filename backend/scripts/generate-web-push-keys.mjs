// Run only when setting up a NEW environment. Rotating these keys invalidates subscriptions.
// Prints JSON for dotnet user-secrets set via stdin; do not commit or share the output.
import { createECDH } from 'node:crypto'
const subject = process.argv[2]
if (!subject || !/^(mailto:[^\s@]+@[^\s@]+|https:\/\/[^\s]+)$/.test(subject)) {
  console.error('Pass your real contact as a mailto: or HTTPS URL.')
  process.exit(1)
}
const ec = createECDH('prime256v1')
ec.generateKeys()
const secret = ec.getPrivateKey()
const privateKey = Buffer.concat([Buffer.alloc(32 - secret.length), secret])
process.stdout.write(JSON.stringify({
  'WebPush:Enabled': true,
  'WebPush:WorkerEnabled': true,
  'WebPush:PublicKey': ec.getPublicKey().toString('base64url'),
  'WebPush:PrivateKey': privateKey.toString('base64url'),
  'WebPush:Subject': subject,
}))
