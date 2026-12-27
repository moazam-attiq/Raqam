// Offline release-package verification. Never prints settings values.
import { existsSync, readFileSync, readdirSync, lstatSync } from 'node:fs'
import { resolve, join, basename, relative, sep } from 'node:path'

const input = process.argv[2]
if (!input) {
  console.error('Usage: node verify-native-publish.mjs <publish-directory>')
  process.exit(1)
}
const root = resolve(input)
const requirements = [
  'Raqam.Api.dll', 'Raqam.Api.deps.json', 'Raqam.Api.runtimeconfig.json',
  'web.config', 'appsettings.json', 'appsettings.Production.json',
  'wwwroot/index.html', 'wwwroot/theme-init.js', 'wwwroot/raqam-push-sw.js',
  'wwwroot/manifest.webmanifest', 'wwwroot/favicon.svg',
  'runtimes/win-x64/native/questpdf_skia.dll',
  'runtimes/win-x64/native/questpdf_qpdf.dll',
]
const fail = (message) => { throw new Error(message) }
const json = (name) => JSON.parse(readFileSync(join(root, name), 'utf8').replace(/^\uFEFF/, ''))
const floor = 16

function verifyFrameworks() {
  const { runtimeOptions } = json('Raqam.Api.runtimeconfig.json')
  if (runtimeOptions?.tfm !== 'net10.0') fail('Incorrect target framework')
  for (const name of ['Microsoft.NETCore.App', 'Microsoft.AspNetCore.App']) {
    const version = runtimeOptions.frameworks?.find(item => item.name === name)?.version
    if (typeof version !== 'string' || !/^10\.0\.\d+$/.test(version)
      || Number(version.split('.')[2]) < floor)
      fail('Runtime patch requirement is missing for ' + name)
  }
  if (runtimeOptions.configProperties?.['System.GC.Server'] !== false)
    fail('Expected workstation GC for a memory-constrained shared host')
  if (existsSync(join(root, 'Raqam.Api')) || existsSync(join(root, 'Raqam.Api.exe')))
    fail('A host-specific app executable was included')
}

function verifyIis() {
  const config = readFileSync(join(root, 'web.config'), 'utf8')
  if (!/processPath="dotnet"/i.test(config)
    || !/arguments="\.\\Raqam\.Api\.dll"/i.test(config)
    || !/stdoutLogEnabled="false"/i.test(config))
    fail('IIS native framework-dependent configuration is incorrect')
  if (/<(?:environmentVariables?|connectionStrings)\b/i.test(config))
    fail('IIS configuration contains environment settings; configure them privately on the host')
}

function verifySettings(name) {
  function scan(object, prefix = '') {
    for (const [key, value] of Object.entries(object ?? {})) {
      const path = (prefix + key).toLowerCase()
      if (value && typeof value === 'object') scan(value, path + ':')
      else if (typeof value === 'string' && value.trim() && (
        path.startsWith('connectionstrings:') ||
        path.startsWith('dataprotection:certificatebase64parts:') ||
        ['seeduser:email', 'seeduser:password', 'dataprotection:certificatebase64',
          'dataprotection:certificatebase64parts',
          'dataprotection:certificatepassword', 'dataprotection:certificatepath',
          'dataprotection:keyspath', 'webpush:privatekey', 'webpush:publickey', 'webpush:subject',
          'hosting:publicorigin'].includes(path)
        || /(?:^|:)(?:password|secret|apikey|privatekey|accesstoken|clientsecret)$/.test(path)))
        fail('Non-empty deployment settings found in ' + name + ' (' + path + ')')
    }
  }
  const settings = json(name)
  scan(settings)
  if (settings.SeedUser?.BootstrapEnabled === true || settings.WebPush?.Enabled === true
    || settings.WebPush?.WorkerEnabled === true || settings.RecurringWorker?.Enabled === true)
    fail('Production bootstrap/workers must be disabled in published defaults')
}

function verifyFiles(directory) {
  for (const name of readdirSync(directory)) {
    const path = join(directory, name)
    const stat = lstatSync(path)
    const rel = relative(root, path)
    if (stat.isSymbolicLink()) fail('Symbolic link in package: ' + rel)
    if (/^(?:\.env(?:\..*)?|secrets\.json|.*\.(?:pfx|p12|pem|key|pdb|map))$/i.test(name))
      fail('Private/debug file in package: ' + rel)
    if (/^appsettings(?:\..*)?\.json$/i.test(name)
      && !['appsettings.json', 'appsettings.Production.json'].includes(rel))
      fail('Unexpected configuration file: ' + rel)
    if (stat.isDirectory()) verifyFiles(path)
    if (rel.startsWith('wwwroot' + sep) && !stat.isDirectory()) {
      const within = relative(join(root, 'wwwroot'), path)
      if (!['index.html', 'theme-init.js', 'raqam-push-sw.js', 'manifest.webmanifest', 'favicon.svg'].includes(within)
        && !within.startsWith('assets' + sep))
        fail('Unexpected public file: ' + rel)
    }
  }
}

function verifyFrontend() {
  const index = readFileSync(join(root, 'wwwroot/index.html'), 'utf8')
  const assets = [...index.matchAll(/(?:src|href)="(\/assets\/[^"]+)"/g)].map(match => match[1])
  if (!assets.some(asset => asset.endsWith('.js')) || !index.includes('src="/theme-init.js"'))
    fail('Frontend entry assets are missing')
  for (const asset of assets)
    if (!existsSync(join(root, 'wwwroot', asset))) fail('Frontend asset is missing: ' + basename(asset))
  const scripts = assets.filter(asset => asset.endsWith('.js'))
    .map(asset => readFileSync(join(root, 'wwwroot', asset), 'utf8')).join('\n')
  if (!scripts.includes('/api/v1')) fail('Same-origin API base URL missing from built frontend')
  const manifest = json('wwwroot/manifest.webmanifest')
  if (manifest.start_url !== '/dashboard' || manifest.scope !== '/') fail('PWA manifest must open the private dashboard with same-origin scope')
}

try {
  for (const name of requirements)
    if (!existsSync(join(root, name))) fail('Missing package file: ' + name)
  verifyFrameworks()
  verifyIis()
  verifyFiles(root)
  verifySettings('appsettings.json')
  verifySettings('appsettings.Production.json')
  verifyFrontend()
  console.log('Native publish verified: patched shared runtimes, IIS, Windows PDF libraries, SPA, service worker, and secret-free defaults.')
} catch (error) {
  console.error('Native publish validation failed: ' + (error instanceof SyntaxError ? 'Invalid configuration JSON' : error.message))
  process.exit(1)
}
