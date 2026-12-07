import type { Collection } from '../domain/models'
import { formatCount, formatDateOnly, formatMoney, formatTime } from '../utils/formatters'

export function CollectionsPage({
  date,
  setDate,
  collection,
  busy,
  onLoad,
}: {
  date: string
  setDate: (date: string) => void
  collection: Collection | null
  busy: string
  onLoad: () => Promise<void>
}) {
  return (
    <section className="panel collection-panel">
      <div className="panel-heading"><div><p className="eyebrow">দৈনিক হিসাব</p><h2>দৈনিক আদায়</h2><p className="muted">টাকা জমা ও বাতিলের তারিখ অনুযায়ী হিসাব।</p></div><span className="step-number">প্রতিবেদন</span></div>
      <div className="report-filters">
        <label>তারিখ<input type="date" value={date} onChange={(event) => setDate(event.target.value)} /></label>
        <button className="primary-button" disabled={busy === 'collection'} onClick={() => void onLoad()}>{busy === 'collection' ? 'প্রতিবেদন লোড হচ্ছে…' : 'প্রতিবেদন দেখুন'}</button>
      </div>
      {collection && (
        <>
          <div className="report-heading"><h3>{collection.branchName}</h3><span>{formatDateOnly(collection.date)} · বাংলাদেশ সময়</span></div>
          <div className="report-summary">
            <div><span>মোট জমা</span><strong>{formatMoney(collection.paymentsReceived)}</strong><small>{formatCount(collection.paymentCount)}টি রসিদ</small></div>
            <div><span>বাতিলের অঙ্ক</span><strong className="negative-money">− {formatMoney(collection.reversedAmount)}</strong><small>{formatCount(collection.reversalCount)}টি বাতিল</small></div>
            <div className="net-card"><span>নিট আদায়</span><strong>{formatMoney(collection.netCollection)}</strong></div>
          </div>
          <div className="student-table-wrap report-table">
            <table><thead><tr><th>লেনদেনের ধরন</th><th>রসিদ</th><th>শিক্ষার্থী</th><th>সময়</th><th>অঙ্ক</th></tr></thead>
              <tbody>{collection.entries.map((entry, index) => (
                <tr key={`${entry.type}-${entry.receiptNumber}-${entry.occurredAt}-${index}`}>
                  <td><span className={entry.type === 'payment' ? 'type-payment' : 'type-reversal'}>{entry.type === 'payment' ? 'জমা' : 'বাতিল'}</span>{entry.reason && <small className="reason-label">{entry.reason}</small>}</td>
                  <td>{entry.receiptNumber}</td><td>{entry.studentName}</td><td>{formatTime(entry.occurredAt)}</td><td className={entry.type === 'payment' ? '' : 'negative-money'}>{entry.type === 'payment' ? '+' : '−'} {formatMoney(entry.amount)}</td>
                </tr>
              ))}
              {collection.entries.length === 0 && <tr><td colSpan={5} className="empty-cell">এই দিনে কোনো লেনদেন নেই।</td></tr>}</tbody>
            </table>
          </div>
        </>
      )}
      {!collection && <div className="report-empty"><span>▤</span><h3>শাখার দৈনিক হিসাব দেখুন</h3><p>উপর থেকে তারিখ বেছে প্রতিবেদন তৈরি করুন।</p></div>}
    </section>
  )
}
