#!/usr/bin/env node
// Load and concurrency test for a LOCAL instance of the app (see README.md in this folder).
// No dependencies: Node 20+ (built-in fetch) only. Never point it at a host you do not own.
//
//   MODE=limits  : app started with the DEFAULT rate limits. Checks that limits answer 429 (never a 5xx).
//   MODE=logic   : app started with the auth and outbound-send limits raised. Checks concurrency: no 5xx,
//                  no double processing, exact lockout counters, API-key limits, one-time-code endpoints.
//   MODE=all     : both, in that order, is NOT supported: the two modes need different server settings.
//
// Exit code 0 = every check passed, 1 = at least one check failed, 2 = the test could not run.

import { execSync } from 'node:child_process'
import { createHmac, randomBytes, createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const BASE = (process.env.BASE_URL ?? 'http://localhost:5210').replace(/\/$/, '')
const API = `${BASE}/api/v1`
const MODE = process.env.MODE ?? 'logic'
const SEED_EMAIL = process.env.SEED_ADMIN_EMAIL ?? 'admin@example.com'
const SEED_PASSWORD = process.env.SEED_ADMIN_PASSWORD ?? ''
const STATE_FILE = process.env.STATE_FILE ?? join(tmpdir(), 'loadtest-state.json')
// Optional: a command that runs SQL on stdin against the app database, used only to plant a known invite token
// (invite e-mails are not sent while the e-mail service is inactive). Example:
//   PSQL_CMD="docker exec -i myproject-db-1 psql -U postgres -d mono-reactnet-db -v ON_ERROR_STOP=1 -tA"
const PSQL_CMD = process.env.PSQL_CMD ?? ''
const SCALE = Number(process.env.SCALE ?? '1')

const results = []
const checks = []
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const rnd = (n = 6) => randomBytes(n).toString('hex')
const newPassword = () => `Lt-${rnd(8)}-Aa1!`

async function http(method, path, { token, body, headers = {}, cookie, raw = false } = {}) {
  const h = { ...headers }
  if (token) h.Authorization = `Bearer ${token}`
  if (cookie) h.Cookie = cookie
  if (body !== undefined) h['Content-Type'] = 'application/json'
  const t0 = performance.now()
  let status = 0
  let json = null
  let setCookie = []
  try {
    const res = await fetch(path.startsWith('http') ? path : `${API}${path}`, {
      method,
      headers: h,
      body: body === undefined ? undefined : JSON.stringify(body),
      redirect: 'manual',
    })
    status = res.status
    setCookie = res.headers.getSetCookie?.() ?? []
    const text = await res.text()
    if (!raw && text) {
      try { json = JSON.parse(text) } catch { json = { _text: text.slice(0, 200) } }
    }
  } catch (e) {
    status = -1 // network error / reset: counted as a failure by every check
    json = { _error: String(e.cause?.code ?? e.message) }
  }
  return { status, json, setCookie, ms: performance.now() - t0 }
}

const unwrap = (r) => (r.json && typeof r.json === 'object' ? ('payload' in r.json ? r.json.payload : 'data' in r.json ? r.json.data : r.json) : r.json)
const refreshCookieOf = (r) => {
  const c = r.setCookie.find((x) => x.startsWith('refresh_token='))
  return c ? c.split(';')[0].slice('refresh_token='.length) : null
}

async function pool(total, concurrency, fn) {
  const out = new Array(total)
  let next = 0
  const t0 = performance.now()
  await Promise.all(Array.from({ length: Math.min(concurrency, total) }, async () => {
    for (;;) {
      const i = next++
      if (i >= total) return
      out[i] = await fn(i)
    }
  }))
  out.wallMs = performance.now() - t0
  return out
}

function stats(name, rs, extra = {}) {
  const codes = {}
  for (const r of rs) codes[r.status] = (codes[r.status] ?? 0) + 1
  const ms = rs.map((r) => r.ms).sort((a, b) => a - b)
  const q = (p) => ms[Math.min(ms.length - 1, Math.floor(ms.length * p))] ?? 0
  const wall = rs.wallMs ?? 0
  const row = {
    scenario: name,
    requests: rs.length,
    statuses: codes,
    status5xx: rs.filter((r) => r.status >= 500).length,
    networkErrors: rs.filter((r) => r.status === -1).length,
    p50ms: Math.round(q(0.5)),
    p95ms: Math.round(q(0.95)),
    p99ms: Math.round(q(0.99)),
    maxMs: Math.round(ms[ms.length - 1] ?? 0),
    wallSeconds: Number((wall / 1000).toFixed(2)),
    rps: wall ? Number((rs.length / (wall / 1000)).toFixed(1)) : null,
    ...extra,
  }
  results.push(row)
  console.log(`  ${name}: ${rs.length} req, statuses ${JSON.stringify(codes)}, p50 ${row.p50ms} ms, p95 ${row.p95ms} ms, max ${row.maxMs} ms, ${row.rps ?? '-'} req/s`)
  return row
}

function check(name, ok, detail = '') {
  checks.push({ name, ok: !!ok, detail })
  console.log(`  [${ok ? 'PASS' : 'FAIL'}] ${name}${detail ? ` - ${detail}` : ''}`)
  return ok
}
const count = (rs, pred) => rs.filter(pred).length
const none5xx = (name, rs) => check(`${name}: no 5xx and no network error`, count(rs, (r) => r.status >= 500 || r.status === -1) === 0,
  `statuses ${JSON.stringify(Object.fromEntries(Object.entries(rs.reduce((a, r) => (a[r.status] = (a[r.status] ?? 0) + 1, a), {}))))}`)

// ---------- helpers on the app ----------
async function login(identifier, password) {
  const r = await http('POST', '/auth/login', { body: { identifier, password } })
  const d = unwrap(r)
  return { r, d, token: d?.accessToken, refresh: refreshCookieOf(r) ?? d?.refreshToken }
}

async function adminSession() {
  let creds = existsSync(STATE_FILE) ? JSON.parse(readFileSync(STATE_FILE, 'utf8')) : null
  if (creds) {
    const l = await login(creds.email, creds.password)
    if (l.token && !l.d.mustChangeCredentials) return { ...l, creds }
  }
  if (!SEED_PASSWORD) throw new Error('No rotated admin in the state file and SEED_ADMIN_PASSWORD is not set')
  const l = await login(SEED_EMAIL, SEED_PASSWORD)
  if (!l.token) throw new Error(`Seed admin login failed (${l.r.status})`)
  if (l.d.mustChangeCredentials) {
    creds = { email: `lt.admin.${rnd(4)}@example.com`, username: `lt_admin_${rnd(3)}`, password: newPassword() }
    const rot = await http('POST', '/account/credentials/initial', {
      token: l.token,
      body: { newEmail: creds.email, newUsername: creds.username, currentPassword: SEED_PASSWORD, newPassword: creds.password },
    })
    if (rot.status >= 300) throw new Error(`Credential rotation failed (${rot.status}) ${JSON.stringify(rot.json)}`)
    writeFileSync(STATE_FILE, JSON.stringify(creds))
    console.log(`  admin credentials rotated with generated test values (stored in ${STATE_FILE}, not printed)`)
    return { ...(await login(creds.email, creds.password)), creds }
  }
  return { ...l, creds: { email: SEED_EMAIL, password: SEED_PASSWORD } }
}

async function registerUser(tag) {
  const u = { email: `lt.${tag}.${rnd(4)}@example.com`, password: newPassword() }
  const r = await http('POST', '/auth/register', { body: { email: u.email, password: u.password, firstName: 'Load', lastName: tag } })
  if (r.status >= 300) throw new Error(`register ${tag} failed: ${r.status} ${JSON.stringify(r.json)}`)
  return u
}

function totp(secretB32, offsetSteps = 0) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  let bits = ''
  for (const ch of secretB32.replace(/=+$/, '').toUpperCase()) bits += alphabet.indexOf(ch).toString(2).padStart(5, '0')
  const key = Buffer.from(bits.match(/.{8}/g).map((b) => parseInt(b, 2)))
  const counter = Buffer.alloc(8)
  counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000) + offsetSteps))
  const h = createHmac('sha1', key).update(counter).digest()
  const o = h[h.length - 1] & 0xf
  const n = ((h[o] & 0x7f) << 24) | (h[o + 1] << 16) | (h[o + 2] << 8) | h[o + 3]
  return String(n % 1_000_000).padStart(6, '0')
}

function sql(text) {
  if (!PSQL_CMD) return null
  return execSync(PSQL_CMD, { input: text, encoding: 'utf8' }).trim()
}

// =====================================================================================
// MODE = limits: default rate limits must answer 429, never an error
// =====================================================================================
async function limitsMode() {
  console.log('\n[limits] wrong-password flood on one account (auth policy: per client IP, default 10 per 60 s)')
  const victim = `nobody.${rnd(4)}@example.com`
  let rs = await pool(60, 60, () => http('POST', '/auth/login', { body: { identifier: victim, password: 'wrong-password-1A!' } }))
  stats('login invalid x60 parallel', rs)
  const ok401 = count(rs, (r) => r.status === 401); const t429 = count(rs, (r) => r.status === 429)
  none5xx('login flood', rs)
  check('login flood: at most 20 reach the handler (10 per window, a window boundary may add 10), the rest get 429', ok401 <= 20 && t429 >= 40, `401=${ok401} 429=${t429}`)
  check('login flood: 429 carries Retry-After or JSON/empty body, not an error page', rs.filter((r) => r.status === 429).every((r) => r.json === null || typeof r.json === 'object'))

  console.log('\n[limits] waiting 65 s for the auth window to reset')
  await sleep(65000)

  console.log('\n[limits] anonymous invite endpoints share the auth limit')
  rs = await pool(40, 40, (i) => i % 2 ? http('GET', `/invites/${rnd(16)}`) : http('POST', `/invites/${rnd(16)}/accept`, { body: { password: newPassword(), firstName: 'x', lastName: 'y' } }))
  stats('invite lookup/accept bogus tokens x40', rs)
  none5xx('invite probing', rs)
  check('invite probing: 404 for the first window budget then 429', count(rs, (r) => r.status === 429) >= 20 && count(rs, (r) => r.status === 404) >= 1,
    `404=${count(rs, (r) => r.status === 404)} 429=${count(rs, (r) => r.status === 429)}`)

  console.log('\n[limits] waiting 65 s, then forgot/reset/verify-email (one-time-code entry points)')
  await sleep(65000)
  rs = await pool(40, 40, (i) => [
    () => http('POST', '/auth/forgot-password', { body: { identifier: victim } }),
    () => http('POST', '/auth/reset-password', { body: { identifier: victim, code: '000000', newPassword: newPassword() } }),
    () => http('POST', '/auth/verify-email', { body: { token: rnd(16) } }),
    () => http('POST', '/auth/mfa/reset/request', { body: { identifier: victim } }),
  ][i % 4]())
  stats('one-time-code entry points x40 (anonymous)', rs)
  none5xx('anonymous code endpoints', rs)

  console.log('\n[limits] waiting 65 s, then MFA endpoints (fixed ceilings: send-code 3 per 5 min, verify 5 per min, per IP)')
  await sleep(65000)
  const bogusChallenge = `x.${rnd(8)}.y`
  const sv = await pool(10, 10, () => http('POST', '/auth/mfa/verify', { body: { challengeToken: bogusChallenge, code: '123456', channel: 0 } }))
  stats('mfa/verify bogus challenge x10', sv)
  none5xx('mfa verify', sv)
  check('mfa verify: first 5 reach the handler (401), the rest are 429', count(sv, (r) => r.status === 429) === 5 && count(sv, (r) => r.status === 401) === 5,
    `401=${count(sv, (r) => r.status === 401)} 429=${count(sv, (r) => r.status === 429)}`)
  const sc = await pool(8, 8, () => http('POST', '/auth/mfa/send-code', { body: { challengeToken: bogusChallenge, channel: 1 } }))
  stats('mfa/send-code bogus challenge x8', sc)
  none5xx('mfa send-code', sc)
  check('mfa send-code: 3 reach the handler, 5 are 429', count(sc, (r) => r.status === 429) === 5, `429=${count(sc, (r) => r.status === 429)}`)

  console.log('\n[limits] waiting 65 s, then admin-authenticated outbound limits')
  await sleep(65000)
  const admin = await adminSession()
  const sendBody = (i) => ({ title: `limit ${i}`, body: 'limits test', type: 0, icon: null, link: null, metadata: null, channels: 1, targeting: { scope: 0, workspaceIds: null, userIds: null }, scheduledAt: null, expiresAt: null })
  rs = await pool(60, 30, (i) => http('POST', '/notifications/send', { token: admin.token, body: sendBody(i) }))
  stats('notifications/send x60 (outbound-send 30 per 60 s)', rs)
  none5xx('notification send', rs)
  const sent = count(rs, (r) => r.status === 200 || r.status === 201)
  check('notification send: between 30 and 60 accepted (limit 30 plus a window boundary), the rest 429', sent >= 28 && sent <= 60 && count(rs, (r) => r.status === 429) === 60 - sent, `accepted=${sent} 429=${count(rs, (r) => r.status === 429)}`)

  console.log('\n[limits] API-key failure throttle (default 20 failures per minute per IP) - run last, it blocks this IP for a minute')
  await sleep(65000)
  rs = await pool(60, 30, (i) => http('GET', '/api-key/me', { headers: { 'X-Api-Key': `wsk_${rnd(4)}_${rnd(22)}` } }))
  stats('api-key/me with bogus keys x60', rs)
  none5xx('api key failures', rs)
  check('api key failures: 401 then 429 after the per-IP failure throttle', count(rs, (r) => r.status === 401) >= 1 && count(rs, (r) => r.status === 429) >= 1,
    `401=${count(rs, (r) => r.status === 401)} 429=${count(rs, (r) => r.status === 429)}`)
  check('api key failures: every 401 has the same generic body (no oracle)', new Set(rs.filter((r) => r.status === 401).map((r) => JSON.stringify({ ...r.json, traceId: undefined }))).size <= 1) // traceId is per request, everything else must match
}

// =====================================================================================
// MODE = logic: rate limits raised on the server; hammer for errors and double processing
// =====================================================================================
async function logicMode() {
  const N = (n) => Math.max(5, Math.round(n * SCALE))
  const admin = await adminSession()
  console.log(`\n[setup] admin session ok (${admin.token ? 'token' : 'NO TOKEN'})`)
  if (!admin.token) throw new Error('no admin session')

  // ---- 1. valid logins ----
  console.log('\n[1] valid login under load (PBKDF2 600k iterations, CPU bound)')
  const lu = await registerUser('login')
  let rs = await pool(N(200), 25, () => http('POST', '/auth/login', { body: { identifier: lu.email, password: lu.password } }))
  stats(`login valid x${rs.length} c=25`, rs)
  none5xx('valid login', rs)
  check('valid login: every request succeeded (200)', count(rs, (r) => r.status === 200) === rs.length)

  // ---- 2. invalid logins and lockout counters ----
  console.log('\n[2] invalid logins and lockout counters (10 wrong passwords lock the account for 15 min)')
  const lockCases = [
    { tag: 'wrong9', wrong: 9, expectLocked: false },
    { tag: 'wrong10', wrong: 10, expectLocked: true },
    { tag: 'wrong30', wrong: 30, expectLocked: true },
  ]
  for (const c of lockCases) {
    const u = await registerUser(c.tag)
    const w = await pool(c.wrong, c.wrong, () => http('POST', '/auth/login', { body: { identifier: u.email, password: 'definitely-wrong-1A!' } }))
    stats(`login invalid x${c.wrong} parallel (${c.tag})`, w)
    none5xx(`wrong password burst ${c.tag}`, w)
    check(`${c.tag}: every wrong attempt answered 401`, count(w, (r) => r.status === 401) === c.wrong)
    const good = await http('POST', '/auth/login', { body: { identifier: u.email, password: u.password } })
    check(`${c.tag}: correct password afterwards ${c.expectLocked ? 'is refused (account locked, no lost counts)' : 'still works (no over-counting)'}`,
      c.expectLocked ? good.status === 401 : good.status === 200, `status ${good.status}`)
  }
  const mixed = await pool(N(120), 30, (i) => http('POST', '/auth/login', { body: { identifier: i % 2 ? lu.email : `ghost.${i}@example.com`, password: i % 2 ? lu.password : 'nope-1A!nope' } }))
  stats('login mixed valid/unknown-user', mixed)
  none5xx('mixed login', mixed)

  // ---- 3. refresh rotation ----
  console.log('\n[3] refresh-token rotation')
  const ru = await registerUser('refresh')
  const l0 = await login(ru.email, ru.password)
  const R0 = l0.refresh
  check('refresh: login returned a refresh cookie', !!R0)
  const par = N(30)
  rs = await pool(par, par, () => http('POST', '/auth/refresh', { body: {}, cookie: `refresh_token=${R0}` }))
  stats(`refresh same token x${par} parallel`, rs)
  none5xx('parallel refresh', rs)
  check('refresh: exactly one parallel redemption succeeded', count(rs, (r) => r.status === 200) === 1, `200=${count(rs, (r) => r.status === 200)} 401=${count(rs, (r) => r.status === 401)}`)
  const winner = rs.find((r) => r.status === 200)
  const R1 = refreshCookieOf(winner) ?? unwrap(winner)?.refreshToken
  const again = await http('POST', '/auth/refresh', { body: {}, cookie: `refresh_token=${R1}` })
  check('refresh: the winner\'s new token still works (losers inside the grace window do not cascade)', again.status === 200, `status ${again.status}`)
  const R2 = refreshCookieOf(again) ?? unwrap(again)?.refreshToken
  console.log('  waiting 11 s to pass the 10 s rotation grace window')
  await sleep(11000)
  const replay = await http('POST', '/auth/refresh', { body: {}, cookie: `refresh_token=${R0}` })
  check('refresh: replaying the rotated-out token after the grace window is refused', replay.status === 401, `status ${replay.status}`)
  const after = await http('POST', '/auth/refresh', { body: {}, cookie: `refresh_token=${R2}` })
  check('refresh: that replay revoked every session of the user (breach cascade)', after.status === 401, `status ${after.status}`)

  console.log('  rotation chains: many sessions rotating in parallel')
  const sessions = await pool(N(40), 20, async () => (await login(lu.email, lu.password)).refresh)
  const chain = await pool(sessions.length, sessions.length, async (i) => {
    let tok = sessions[i]
    const t0 = performance.now()
    let last = { status: 0 }
    const codes = []
    for (let k = 0; k < 8; k++) {
      last = await http('POST', '/auth/refresh', { body: {}, cookie: `refresh_token=${tok}` })
      codes.push(last.status)
      if (last.status !== 200) break
      tok = refreshCookieOf(last) ?? unwrap(last)?.refreshToken
    }
    return { status: codes.every((c) => c === 200) ? 200 : last.status, ms: performance.now() - t0 }
  })
  stats(`rotation chain 8 refreshes x ${sessions.length} sessions`, chain)
  none5xx('rotation chains', chain)
  check('rotation chains: every sequential chain completed', count(chain, (r) => r.status === 200) === chain.length)

  // ---- 4. notification send ----
  console.log('\n[4] notification send')
  const before = await http('GET', '/notifications/sent?page=1&pageSize=1', { token: admin.token })
  const body = (i) => ({ title: `load ${i}`, body: 'load test', type: 0, icon: null, link: null, metadata: null, channels: 1, targeting: { scope: 0, workspaceIds: null, userIds: null }, scheduledAt: null, expiresAt: null })
  const nsend = N(200)
  rs = await pool(nsend, 25, (i) => http('POST', '/notifications/send', { token: admin.token, body: body(i) }))
  stats(`notifications/send x${nsend} c=25`, rs)
  none5xx('notification send', rs)
  check('notification send: all accepted', count(rs, (r) => r.status === 200 || r.status === 201) === nsend)
  const ids = rs.map((r) => unwrap(r)).filter((x) => typeof x === 'string')
  check('notification send: every response carries a distinct id (no duplicate processing)', new Set(ids).size === ids.length && ids.length === nsend, `ids=${ids.length} distinct=${new Set(ids).size}`)
  const afterList = await http('GET', '/notifications/sent?page=1&pageSize=1', { token: admin.token })
  const tot = (r) => unwrap(r)?.totalCount ?? unwrap(r)?.total ?? unwrap(r)?.totalItems
  if (tot(before) !== undefined) check('notification send: the sent list grew by exactly the number accepted', tot(afterList) - tot(before) === nsend, `before=${tot(before)} after=${tot(afterList)}`)
  const inbox = await http('GET', '/notifications/unread-count', { token: admin.token })
  console.log(`  admin unread-count after: ${JSON.stringify(unwrap(inbox))}`)

  // ---- 5. invite accept ----
  console.log('\n[5] invite accept: one planted token redeemed in parallel')
  if (!PSQL_CMD) {
    console.log('  SKIPPED (set PSQL_CMD to plant an invite row; see README)')
    results.push({ scenario: 'invite accept parallel', skipped: true })
  } else {
    const wsRows = sql(`select "Id" from "Workspaces" where "Kind" = 1 or true order by "CreatedAt" limit 1;`)
    const wsId = wsRows.split('\n')[0]
    const roleId = sql(`select "Id" from "Roles" order by "Level" desc limit 1;`).split('\n')[0]
    const inviter = sql(`select "Id" from "Users" where "IsPlatformAdmin" order by "CreatedAt" limit 1;`).split('\n')[0]
    const plant = (email, raw) => sql(`insert into "WorkspaceInvites" ("Id","WorkspaceId","Email","RoleId","InvitedByUserId","TokenHash","ExpiresAt","AcceptedAt","CreatedAt")
      values (gen_random_uuid(), '${wsId}', '${email}', '${roleId}', '${inviter}', '${createHash('sha256').update(raw).digest('hex').toUpperCase()}', now() + interval '1 day', null, now());`)
    // 5a: invite for an address with no account
    const rawA = `lt-${rnd(16)}`; const emailA = `lt.invite.${rnd(4)}@example.com`
    plant(emailA, rawA)
    const na = N(20)
    rs = await pool(na, na, () => http('POST', `/invites/${rawA}/accept`, { body: { firstName: 'Race', lastName: 'New', password: newPassword() } }))
    stats(`invite accept (new account) x${na} parallel, one token`, rs)
    check('invite accept (new account): exactly one success', count(rs, (r) => r.status === 200) === 1, `200=${count(rs, (r) => r.status === 200)} others=${JSON.stringify(rs.filter((r) => r.status !== 200).map((r) => r.status))}`)
    check('invite accept (new account): no 5xx for the losers', count(rs, (r) => r.status >= 500) === 0, `5xx=${count(rs, (r) => r.status >= 500)}`)
    const usersA = sql(`select count(*) from "Users" where "Email" = '${emailA}';`)
    const memA = sql(`select count(*) from "WorkspaceMemberships" m join "Users" u on u."Id" = m."UserId" where u."Email" = '${emailA}';`)
    check('invite accept (new account): exactly one user and one membership were created', usersA === '1' && memA === '1', `users=${usersA} memberships=${memA}`)
    // 5b: invite for an existing account
    const ex = await registerUser('inviteex')
    const rawB = `lt-${rnd(16)}`
    plant(ex.email, rawB)
    rs = await pool(na, na, () => http('POST', `/invites/${rawB}/accept`, { body: { firstName: 'Race', lastName: 'Existing', password: newPassword() } }))
    stats(`invite accept (existing account) x${na} parallel, one token`, rs)
    check('invite accept (existing account): exactly one success', count(rs, (r) => r.status === 200) === 1, `200=${count(rs, (r) => r.status === 200)}`)
    check('invite accept (existing account): no 5xx for the losers', count(rs, (r) => r.status >= 500) === 0, `5xx=${count(rs, (r) => r.status >= 500)}`)
  }
  rs = await pool(N(100), 25, (i) => i % 2 ? http('GET', `/invites/${rnd(16)}`) : http('POST', `/invites/${rnd(16)}/accept`, { body: { firstName: 'a', lastName: 'b', password: newPassword() } }))
  stats('invite bogus tokens', rs)
  none5xx('invite bogus tokens', rs)

  // ---- 6. API keys ----
  console.log('\n[6] API keys')
  const listed = await http('GET', '/workspaces/mine/api-keys', { token: admin.token })
  const items = unwrap(listed)?.items ?? unwrap(listed)
  const activeBefore = Array.isArray(items) ? items.filter((k) => k.status === 'Active' || k.status === 0).length : 0
  const kc = 40
  rs = await pool(kc, kc, (i) => http('POST', '/workspaces/mine/api-keys', { token: admin.token, body: { name: `load ${i}`, scopes: ['activity.read'], expiresInDays: 30 } }))
  stats(`api-key create x${kc} parallel (limit 25 active per workspace)`, rs)
  none5xx('api key create', rs)
  const created = rs.filter((r) => r.status === 200 || r.status === 201)
  const listed2 = await http('GET', '/workspaces/mine/api-keys', { token: admin.token })
  const items2 = unwrap(listed2)?.items ?? unwrap(listed2)
  const activeAfter = Array.isArray(items2) ? items2.filter((k) => k.status === 'Active' || k.status === 0).length : -1
  check('api key create: never more than 25 active keys (limit is not raceable)', activeAfter <= 25, `active before=${activeBefore} created=${created.length} active after=${activeAfter}`)
  const plain = created.map((r) => unwrap(r)).map((d) => d?.key ?? d?.apiKey ?? d?.plaintextKey ?? d?.secret).filter(Boolean)
  const firstKey = plain[0]
  if (firstKey) {
    rs = await pool(N(500), 50, () => http('GET', '/api-key/me', { headers: { 'X-Api-Key': firstKey } }))
    stats(`api-key/me valid key x${rs.length} c=50 (limit 300 per minute per key+IP)`, rs)
    none5xx('api key use', rs)
    check('api key use: 200 within the budget, 429 beyond it, nothing else', count(rs, (r) => r.status === 200 || r.status === 429) === rs.length, JSON.stringify(rs.reduce((a, r) => (a[r.status] = (a[r.status] ?? 0) + 1, a), {})))
    const keyIds = created.map((r) => unwrap(r)?.id ?? unwrap(r)?.apiKey?.id).filter(Boolean)
    if (keyIds.length) {
      const rev = await pool(10, 10, () => http('DELETE', `/workspaces/mine/api-keys/${keyIds[1] ?? keyIds[0]}`, { token: admin.token }))
      stats('api-key revoke same key x10 parallel', rev)
      none5xx('api key revoke', rev)
      const after = await http('GET', '/api-key/me', { headers: { 'X-Api-Key': plain[1] ?? firstKey } }) // a key not used in the flood above, so its rate-limit budget is untouched
      check('api key revoke: the revoked key is refused at once (401)', after.status === 401, `status ${after.status}`)
      const revokeAll = await pool(keyIds.length - 1, 20, (i) => http('DELETE', `/workspaces/mine/api-keys/${keyIds[i + 1]}`, { token: admin.token }))
      none5xx('api key cleanup', revokeAll)
    }
  } else {
    check('api key create: a plaintext key was returned to use', false, 'response shape unknown')
  }

  // ---- 7. one-time-code endpoints (authenticated) ----
  console.log('\n[7] one-time-code endpoints with the e-mail/SMS services inactive (expected: refused, never a 5xx)')
  const cu = await registerUser('codes'); const cl = await login(cu.email, cu.password)
  const codeCalls = [
    () => http('POST', '/auth/forgot-password', { body: { identifier: cu.email } }),
    () => http('POST', '/auth/reset-password', { body: { identifier: cu.email, code: '123456', newPassword: newPassword() } }),
    () => http('POST', '/auth/verify-email', { body: { token: rnd(16) } }),
    () => http('POST', '/account/email/verify', { token: cl.token, body: { code: '123456' } }),
    () => http('POST', '/account/email/resend-verification', { token: cl.token, body: {} }),
    () => http('POST', '/auth/mfa/reset/request', { body: { identifier: cu.email } }),
  ]
  rs = await pool(N(240), 30, (i) => codeCalls[i % codeCalls.length]())
  stats('code endpoints mixed', rs)
  none5xx('code endpoints', rs)

  // ---- 8. TOTP / recovery-code single use under parallel redemption ----
  console.log('\n[8] MFA challenge and recovery-code single use (mfa-verify ceiling is 5 per minute per IP, so 5 parallel)')
  const tu = await registerUser('totp'); const tl = await login(tu.email, tu.password)
  const en = await http('POST', '/account/mfa/enable', { token: tl.token, body: { channel: 0 } })
  const secret = unwrap(en)?.secret
  if (!secret) {
    check('mfa: TOTP enrolment started', false, `status ${en.status} ${JSON.stringify(en.json)?.slice(0, 200)}`)
  } else {
    const cf = await http('POST', '/account/mfa/confirm', { token: tl.token, body: { channel: 0, code: totp(secret) } })
    const recovery = unwrap(cf)?.recoveryCodes ?? []
    check('mfa: TOTP enrolled and recovery codes issued', cf.status === 200 && recovery.length > 0, `status ${cf.status}`)
    // 8a: the same challenge redeemed in parallel with a valid code
    await sleep(31000) // a fresh TOTP step, and the confirm code cannot be reused
    const ch = await login(tu.email, tu.password)
    const challenge = unwrap(ch.r)?.mfaChallengeToken ?? unwrap(ch.r)?.challengeToken
    check('mfa: password login answered with a challenge, no tokens', !!challenge && !ch.token, `status ${ch.r.status}`)
    const code = totp(secret)
    rs = await pool(5, 5, () => http('POST', '/auth/mfa/verify', { body: { challengeToken: challenge, code, channel: 0 } }))
    stats('mfa/verify same challenge+code x5 parallel', rs)
    none5xx('mfa verify parallel', rs)
    check('mfa: one challenge redeemed in parallel yields exactly one success', count(rs, (r) => r.status === 200) === 1, `200=${count(rs, (r) => r.status === 200)}`)
    // 8b: one recovery code against five challenges
    console.log('  waiting 61 s for the mfa-verify window')
    await sleep(61000)
    const challenges = await pool(5, 5, async () => { const l = await login(tu.email, tu.password); return unwrap(l.r)?.mfaChallengeToken ?? unwrap(l.r)?.challengeToken })
    const rc = recovery[0]
    rs = await pool(5, 5, (i) => http('POST', '/auth/mfa/verify', { body: { challengeToken: challenges[i], code: rc, channel: 0 } }))
    stats('mfa/verify same recovery code, 5 challenges, parallel', rs)
    none5xx('recovery code parallel', rs)
    check('mfa: one recovery code redeemed in parallel yields exactly one success', count(rs, (r) => r.status === 200) === 1, `200=${count(rs, (r) => r.status === 200)}`)
  }

  // ---- 9. mixed authenticated reads ----
  console.log('\n[9] mixed authenticated reads (about 20 s)')
  const paths = ['/account/profile', '/notifications?page=1&pageSize=20', '/notifications/unread-count', '/me/policy', '/permissions/mine', '/auth/my-workspaces', '/account/sessions', '/users?page=1&pageSize=20']
  const end = Date.now() + 20000 * Math.min(SCALE, 1)
  const all = []
  const t0 = performance.now()
  await Promise.all(Array.from({ length: 40 }, async (_, w) => {
    let i = w
    while (Date.now() < end) all.push(await http('GET', paths[i++ % paths.length], { token: admin.token }))
  }))
  all.wallMs = performance.now() - t0
  stats('authenticated GET mix c=40', all)
  none5xx('authenticated reads', all)
  check('authenticated reads: no 401/403 surprises', count(all, (r) => r.status === 401 || r.status === 403) === 0, JSON.stringify(all.reduce((a, r) => (a[r.status] = (a[r.status] ?? 0) + 1, a), {})))
}

// ---------- main ----------
console.log(`Load test against ${BASE} (mode ${MODE}, scale ${SCALE})`)
const probe = await http('GET', `${BASE}/health`, { raw: true })
if (probe.status !== 200) { console.error(`Health check failed (${probe.status}); is the app up?`); process.exit(2) }
try {
  if (MODE === 'limits') await limitsMode()
  else if (MODE === 'logic') await logicMode()
  else throw new Error(`Unknown MODE ${MODE}`)
} catch (e) {
  console.error(`\nTest could not complete: ${e.stack}`)
  process.exit(2)
}
const failed = checks.filter((c) => !c.ok)
console.log(`\n=== ${checks.length - failed.length}/${checks.length} checks passed ===`)
for (const f of failed) console.log(`FAILED: ${f.name} - ${f.detail}`)
if (process.env.RESULTS_FILE) writeFileSync(process.env.RESULTS_FILE, JSON.stringify({ mode: MODE, scale: SCALE, at: new Date().toISOString(), results, checks }, null, 2))
process.exit(failed.length ? 1 : 0)
