import { useEffect, useState } from 'react'
import type { DueReport } from '../domain/models'
import type { LedgerService } from '../services/LedgerService'
import type { SubmitAction } from '../types/ui'
import { formatCount, formatMoney } from '../utils/formatters'

export function DueReportPage({
  ledger,
  branchId,
  busy,
  submit,
}: {
  ledger: LedgerService
  branchId: string
  busy: string
  submit: SubmitAction
}) {
  const [report, setReport] = useState<DueReport | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!branchId) return
    let active = true
    ledger.getDueReport(branchId).then(
      (result) => { if (active) setReport(result) },
      (reason: unknown) => { if (active) setError(reason instanceof Error ? reason.message : 'প্রতিবেদন লোড করা যায়নি।') },
    )
    return () => { active = false }
  }, [ledger, branchId])

  function reload() {
    void submit('dues', async () => {
      setReport(await ledger.getDueReport(branchId))
      setError('')
    }, 'প্রতিবেদন হালনাগাদ হয়েছে।')
  }

  return (
    <section className="panel collection-panel">
      <div className="panel-heading">
        <div><p className="eyebrow">শাখার হিসাব</p><h2>বকেয়া প্রতিবেদন</h2><p className="muted">এই শাখায় ভর্তি হওয়া শিক্ষার্থীদের বকেয়া, প্রশিক্ষণ কর্মসূচি অনুযায়ী।</p></div>
        <button className="subtle-button" type="button" disabled={!branchId || busy === 'dues'} onClick={reload}>
          {busy === 'dues' ? 'হালনাগাদ হচ্ছে…' : '↻ হালনাগাদ করুন'}
        </button>
      </div>
      {!branchId && <p className="muted">উপরে একটি শাখা নির্বাচন করুন।</p>}
      {error && <p className="field-error" role="alert">{error}</p>}
      {branchId && !report && !error && <p className="muted">প্রতিবেদন লোড হচ্ছে…</p>}
      {report && (
        <>
          <div className="report-heading"><h3>{report.branchName}</h3><span>{formatCount(report.studentCount)} জন শিক্ষার্থী</span></div>
          <div className="report-summary">
            <div><span>মোট প্রদেয়</span><strong>{formatMoney(report.totalPayable)}</strong></div>
            <div><span>মোট জমা</span><strong>{formatMoney(report.totalPaid)}</strong></div>
            <div className="net-card"><span>মোট বকেয়া</span><strong>{formatMoney(report.totalDue)}</strong></div>
          </div>
          <div className="student-table-wrap report-table">
            <table>
              <thead><tr><th>প্রশিক্ষণ কর্মসূচি</th><th>শিক্ষার্থী</th><th>প্রদেয়</th><th>জমা</th><th>বকেয়া</th></tr></thead>
              <tbody>
                {report.programs.map((program) => (
                  <tr key={program.programId}>
                    <td>{program.programName}</td><td>{formatCount(program.studentCount)} জন</td>
                    <td>{formatMoney(program.totalPayable)}</td><td>{formatMoney(program.totalPaid)}</td><td>{formatMoney(program.totalDue)}</td>
                  </tr>
                ))}
                {report.programs.length === 0 && <tr><td colSpan={5} className="empty-cell">এই শাখায় এখনো কেউ ভর্তি হয়নি।</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  )
}
