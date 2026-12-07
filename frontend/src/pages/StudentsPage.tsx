import type { Branch, StudentDetail, StudentSummary } from '../domain/models'
import type { LedgerService } from '../services/LedgerService'
import type { FieldErrors, SubmitAction } from '../types/ui'
import { StudentDetails } from '../components/StudentDetails'
import { StudentSearch } from '../components/StudentSearch'
import { formatCount, formatMoney } from '../utils/formatters'

export function StudentsPage({
  ledger,
  students,
  search,
  onSearchChange,
  selectedStudent,
  loadingStudent,
  onOpenStudent,
  onRefreshStudents,
  onReload,
  loadError,
  activeBranch,
  branches,
  busy,
  submit,
  fieldErrors,
}: {
  ledger: LedgerService
  students: StudentSummary[]
  search: string
  onSearchChange: (value: string) => void
  selectedStudent: StudentDetail | null
  loadingStudent: boolean
  onOpenStudent: (id: string) => Promise<void>
  onRefreshStudents: () => Promise<void>
  onReload: () => Promise<void>
  loadError: string
  activeBranch: string
  branches: Branch[]
  busy: string
  submit: SubmitAction
  fieldErrors: FieldErrors
}) {
  async function reloadStudent() {
    if (!selectedStudent) return
    await Promise.all([onOpenStudent(selectedStudent.id), onRefreshStudents()])
  }

  return (
    <section className="content-grid">
      <div className="panel student-list-panel">
        <div className="panel-heading">
          <div><p className="eyebrow">হিসাবখাতা</p><h2>শিক্ষার্থীর তালিকা</h2></div>
        </div>
        <div className="student-list-toolbar">
          <StudentSearch value={search} onChange={onSearchChange} />
          <span className="search-result-count">{formatCount(students.length)} জন</span>
        </div>
        <div className="student-table-wrap">
          <table>
            <thead><tr><th>শিক্ষার্থী ও কর্মসূচি</th><th>প্রদেয়</th><th>জমা</th><th>বকেয়া</th></tr></thead>
            <tbody>
              {students.map((student) => (
                <tr key={student.id} className={selectedStudent?.id === student.id ? 'selected-row' : ''} onClick={() => void onOpenStudent(student.id)}>
                  <td><strong>{student.name}</strong><small>{student.mobile}</small><small>{student.programName}</small></td>
                  <td>{formatMoney(student.totalPayable)}</td>
                  <td>{formatMoney(student.totalPaid)}</td>
                  <td><span className={student.due > 0 ? 'due-pill' : 'paid-pill'}>{formatMoney(student.due)}</span></td>
                </tr>
              ))}
              {students.length === 0 && <tr><td colSpan={4} className={loadError ? 'empty-cell field-error' : 'empty-cell'}>{loadError || (search ? 'এই অনুসন্ধানে কোনো শিক্ষার্থী পাওয়া যায়নি।' : 'এখনো কোনো শিক্ষার্থী যোগ করা হয়নি।')}</td></tr>}
            </tbody>
          </table>
        </div>
        <button className="subtle-button" type="button" disabled={busy === 'refresh'} onClick={() => void submit('refresh', onReload, 'তালিকা হালনাগাদ হয়েছে।')}>
          {busy === 'refresh' ? 'হালনাগাদ হচ্ছে…' : '↻ তালিকা হালনাগাদ করুন'}
        </button>
      </div>
      <div className="detail-column">
        {loadingStudent && <div className="panel empty-state">শিক্ষার্থীর হিসাব লোড হচ্ছে…</div>}
        {!loadingStudent && selectedStudent && (
          <StudentDetails
            ledger={ledger}
            student={selectedStudent}
            activeBranch={activeBranch}
            busy={busy}
            submit={submit}
            fieldErrors={fieldErrors}
            reload={reloadStudent}
            branches={branches}
          />
        )}
        {!loadingStudent && !selectedStudent && (
          <div className="panel empty-state">
            <span className="empty-icon">৳</span>
            <h3>হিসাব দেখতে শিক্ষার্থী বেছে নিন</h3>
            <p>জমা, বকেয়া ও রসিদের তথ্য দেখতে তালিকা থেকে একজন শিক্ষার্থী নির্বাচন করুন।</p>
          </div>
        )}
      </div>
    </section>
  )
}
