// Load test for payments. Needs Node 18+ and a running API; no packages to install.
//
//   node scripts/load-test.mjs
//
// API_URLS     comma-separated API instances (default http://localhost:8080)
// PAYMENTS     number of payments to send        (default 1000)
// CONCURRENCY  payments in flight at once        (default 200)
// STUDENTS     students the payments are spread over (default 100)
//
// It creates a branch, a program and students that stay in the database, and uses one of the
// 99 branch codes on every run. Point it at a disposable database.

const urls = (process.env.API_URLS ?? 'http://localhost:8080').split(',').map((url) => url.trim().replace(/\/$/, ''))
const PAYMENTS = Number(process.env.PAYMENTS ?? 1000)
const CONCURRENCY = Number(process.env.CONCURRENCY ?? 200)
const STUDENTS = Number(process.env.STUDENTS ?? 100)
const AMOUNT = 100

let turn = 0
async function request(path, body) {
  const url = urls[turn++ % urls.length] + path
  const response = await fetch(url, body && {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  return { status: response.status, data: await response.json().catch(() => null) }
}

async function expectData(path, body) {
  const { status, data } = await request(path, body)
  if (status >= 300) throw new Error(`${path} returned ${status}: ${JSON.stringify(data)}`)
  return data
}

async function pool(count, limit, work) {
  let next = 0
  await Promise.all(Array.from({ length: Math.min(limit, count) }, async () => {
    while (next < count) await work(next++)
  }))
}

const run = new Date().toISOString()
const branch = await expectData('/branches', { name: `Load ${run}` })
// Each student can take only half of the payments aimed at them, so the rest must be refused with 422.
const fee = Math.max(1, Math.floor(PAYMENTS / STUDENTS / 2)) * AMOUNT
const program = await expectData('/programs', { name: `Load ${run}`, courses: [{ name: 'Course', fee }] })
const students = []
await pool(STUDENTS, 20, async (index) => {
  students.push(await expectData('/students', {
    name: `Load student ${index}`, mobile: '01700000000', branchId: branch.id,
    programId: program.id, courseIds: [program.courses[0].id], discountPercent: 0,
  }))
})

const statuses = {}
const latencies = []
const started = performance.now()
await pool(PAYMENTS, CONCURRENCY, async (index) => {
  const before = performance.now()
  let status
  try {
    status = (await request(`/students/${students[index % STUDENTS].id}/payments`, { branchId: branch.id, amount: AMOUNT })).status
  } catch {
    status = 'network error'
  }
  latencies.push(performance.now() - before)
  statuses[status] = (statuses[status] ?? 0) + 1
})
const seconds = (performance.now() - started) / 1000

// Verify the ledger rules after the run.
const receipts = []
let overpaid = 0
await pool(STUDENTS, 20, async (index) => {
  const account = await expectData(`/students/${students[index].id}`)
  if (account.due < 0) overpaid++
  receipts.push(...account.payments.map((payment) => Number(payment.receiptNumber.slice(2))))
})
receipts.sort((a, b) => a - b)
const gapless = receipts.every((sequence, index) => sequence === index + 1)

latencies.sort((a, b) => a - b)
const percentile = (p) => Math.round(latencies[Math.ceil((p / 100) * latencies.length) - 1])
const unexpected = Object.keys(statuses).filter((status) => status !== '201' && status !== '422')

console.log(`instances: ${urls.length}, payments: ${PAYMENTS}, concurrency: ${CONCURRENCY}, students: ${STUDENTS}`)
console.log(`statuses: ${JSON.stringify(statuses)}`)
console.log(`duration: ${seconds.toFixed(1)} s, throughput: ${Math.round(PAYMENTS / seconds)} requests/s`)
console.log(`latency ms: p50 ${percentile(50)}, p95 ${percentile(95)}, p99 ${percentile(99)}`)
console.log(`receipts: ${receipts.length}, gapless and unique: ${gapless}, overpaid students: ${overpaid}`)

if (!gapless || overpaid > 0 || unexpected.length > 0 || receipts.length !== (statuses[201] ?? 0)) {
  console.error('FAILED')
  process.exit(1)
}
console.log('PASSED')
