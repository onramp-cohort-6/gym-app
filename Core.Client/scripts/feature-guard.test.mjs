// Runs FeatureGuard in headless Chrome against the Vite dev server: no test packages needed.
// Set CHROME_PATH if Chrome is not in the default place.
import assert from 'node:assert/strict'
import { execFile } from 'node:child_process'
import { existsSync } from 'node:fs'
import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { after, before, test } from 'node:test'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'
import react from '@vitejs/plugin-react'
import { createServer } from 'vite'

const root = fileURLToPath(new URL('..', import.meta.url))
const testDir = path.join(root, 'src/components/FeatureGuard/test')
const chrome = [
    process.env.CHROME_PATH,
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
    '/usr/bin/google-chrome',
    'C:/Program Files/Google/Chrome/Application/chrome.exe',
].find((file) => file && existsSync(file))

const html = `<div id="root"></div>
<script type="module" src="/src/components/FeatureGuard/test/harness.tsx"></script>`

let server, profile, origin

before(async () => {
    profile = await mkdtemp(path.join(tmpdir(), 'feature-guard-'))
    server = await createServer({
        root,
        configFile: false,
        logLevel: 'error',
        server: { port: 0 },
        cacheDir: path.join(profile, 'vite'),
        optimizeDeps: {
            entries: ['src/components/FeatureGuard/test/harness.tsx'],
        },
        resolve: {
            alias: {
                '@/hooks/useMePolicy': path.join(testDir, 'useMePolicy.stub.ts'),
                '@': path.join(root, 'src'),
            },
        },
        plugins: [
            react(),
            {
                name: 'harness-page',
                configureServer: (vite) => () =>
                    vite.middlewares.use(async (req, res) => {
                        res.setHeader('Content-Type', 'text/html')
                        res.end(
                            await vite.transformIndexHtml(req.originalUrl, html),
                        )
                    }),
            },
        ],
    })
    await server.listen()
    origin = `http://localhost:${server.httpServer.address().port}`
})

after(async () => {
    await server?.close()
    await rm(profile, { recursive: true, force: true })
})

async function open(url) {
    assert.ok(chrome, 'Chrome not found: set CHROME_PATH')
    const { stdout } = await promisify(execFile)(
        chrome,
        [
            '--headless=new',
            `--user-data-dir=${profile}`,
            '--virtual-time-budget=10000',
            '--dump-dom',
            origin + url,
        ],
        { timeout: 60_000, maxBuffer: 10_000_000 },
    )
    const result = stdout.match(/data-result="([^"]*)"/)?.[1]
    assert.ok(result, `the harness did not finish:\n${stdout.slice(0, 500)}`)
    return JSON.parse(decodeURIComponent(result))
}

for (const [name, start] of [
    ['from inside the app', '/'],
    ['on a direct load', '/shop'],
]) {
    test(`feature off, ${name}: exactly one redirect`, async () => {
        const result = await open(`${start}?feature=off`)
        assert.equal(result.redirects, 1)
        assert.deepEqual(result.errors, [])
        assert.equal(result.path, '/access-denied')
        assert.match(result.text, /Access Denied!/)
    })

    test(`feature on, ${name}: the page renders`, async () => {
        const result = await open(`${start}?feature=on`)
        assert.equal(result.redirects, 0)
        assert.deepEqual(result.errors, [])
        assert.equal(result.text, 'shop page')
        assert.ok(!result.beforePolicy.includes('shop page'))
        assert.ok(!result.beforePolicy.includes('access denied'))
    })
}
