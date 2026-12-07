import { useState } from 'react'
import type { FormEvent } from 'react'
import type { Branch, Program } from '../domain/models'
import { allocateDiscount, calculateDiscount } from '../domain/feeAllocation'
import type { LedgerService } from '../services/LedgerService'
import type { FieldErrors, SubmitAction } from '../types/ui'
import { FieldError } from '../components/FieldError'
import { formatMoney } from '../utils/formatters'

export function EnrollmentPage({
  ledger,
  branches,
  programs,
  activeBranch,
  busy,
  submit,
  fieldErrors,
  onEnrolled,
}: {
  ledger: LedgerService
  branches: Branch[]
  programs: Program[]
  activeBranch: string
  busy: string
  submit: SubmitAction
  fieldErrors: FieldErrors
  onEnrolled: (id: string) => Promise<void>
}) {
  const [name, setName] = useState('')
  const [mobile, setMobile] = useState('')
  const [programId, setProgramId] = useState('')
  const [courseIds, setCourseIds] = useState<string[]>([])
  const [discountPercent, setDiscountPercent] = useState('0')
  const program = programs.find((item) => item.id === programId)
  const pickedCourses = program?.courses.filter((course) => courseIds.includes(course.id)) ?? []
  const totalFee = pickedCourses.reduce((total, course) => total + course.fee, 0)
  const percent = Number(discountPercent)
  const discount = calculateDiscount(totalFee, percent)
  // Allocate in the server's course order (by ID), so tied remainders go to the same course.
  const byId = [...pickedCourses].sort((a, b) => a.id.localeCompare(b.id))
  const shares = allocateDiscount(byId.map((course) => course.fee), discount)
  const allocation = pickedCourses.map((course) => shares[byId.indexOf(course)] ?? 0)

  return (
    <form className="panel enrollment-panel" noValidate onSubmit={(event: FormEvent) => {
      event.preventDefault()
      void submit('enroll', async () => {
        const result = await ledger.enrollStudent({
          name,
          mobile,
          branchId: activeBranch || '00000000-0000-0000-0000-000000000000',
          programId: programId || '00000000-0000-0000-0000-000000000000',
          courseIds,
          discountPercent: percent,
        })
        setName('')
        setMobile('')
        setCourseIds([])
        setDiscountPercent('0')
        await onEnrolled(result.id)
      }, 'শিক্ষার্থীর ভর্তি সম্পন্ন হয়েছে।')
    }}>
      <div className="panel-heading"><div><p className="eyebrow">নতুন ভর্তি</p><h2>শিক্ষার্থী ভর্তি</h2><p className="muted">ভর্তির সময়ের ফি হিসাব সংরক্ষিত থাকবে।</p></div><span className="step-number">০১</span></div>
      <div className="enrollment-fields">
        <label>শিক্ষার্থীর নাম<input required maxLength={160} aria-invalid={Boolean(fieldErrors.name)} value={name} onChange={(event) => setName(event.target.value)} placeholder="পূর্ণ নাম" /><FieldError message={fieldErrors.name} /></label>
        <label>মোবাইল নম্বর<input required maxLength={32} aria-invalid={Boolean(fieldErrors.mobile)} value={mobile} onChange={(event) => setMobile(event.target.value)} placeholder="০১৭০০০০০০০০" /><FieldError message={fieldErrors.mobile} /></label>
        <label>প্রশিক্ষণ কর্মসূচি<select required aria-invalid={Boolean(fieldErrors.programId)} value={programId} onChange={(event) => { setProgramId(event.target.value); setCourseIds([]) }}><option value="">প্রশিক্ষণ কর্মসূচি বাছুন</option>{programs.map((item) => <option value={item.id} key={item.id}>{item.name}</option>)}</select><FieldError message={fieldErrors.programId} /></label>
        <label>ছাড়ের হার (%)<input type="number" min="0" max="100" step="0.01" aria-invalid={Boolean(fieldErrors.discountPercent)} value={discountPercent} onChange={(event) => setDiscountPercent(event.target.value)} /><FieldError message={fieldErrors.discountPercent} /></label>
      </div>
      <p className="cashier-note admission-branch">ভর্তির শাখা: <strong>{branches.find((branch) => branch.id === activeBranch)?.name ?? 'উপরে শাখা নির্বাচন করুন'}</strong></p>

      <div className="course-selection">
        <div className="section-title"><h3>কোর্স বেছে নিন</h3><span>এক বা একাধিক</span></div>
        <FieldError message={fieldErrors.courseIds} />
        {!program && <p className="muted">আগে একটি প্রশিক্ষণ কর্মসূচি নির্বাচন করুন।</p>}
        {program?.courses.map((course) => (
          <label className="course-option" key={course.id}>
            <input type="checkbox" checked={courseIds.includes(course.id)} onChange={(event) => setCourseIds((current) => event.target.checked ? [...current, course.id] : current.filter((id) => id !== course.id))} />
            <span className="checkmark"></span><span className="course-option-name">{course.name}</span><strong>{formatMoney(course.fee)}</strong>
          </label>
        ))}
      </div>

      <div className="fee-preview">
        <div className="section-title"><h3>ভর্তির হিসাব</h3><span>কোর্স অনুযায়ী হিসাব</span></div>
        {pickedCourses.map((course, index) => (
          <div className="preview-row" key={course.id}><span>{course.name}</span><span>{formatMoney(course.fee)}</span><span className="discount-text">− {formatMoney(allocation[index])}</span><strong>{formatMoney(course.fee - allocation[index])}</strong></div>
        ))}
        <div className="preview-total"><span>মোট ফি</span><strong>{formatMoney(totalFee)}</strong><span>ছাড়</span><strong className="discount-text">− {formatMoney(discount)}</strong><span>সর্বমোট প্রদেয়</span><strong>{formatMoney(totalFee - discount)}</strong></div>
      </div>
      <button className="primary-button wide-button" disabled={busy === 'enroll' || !branches.length || !programs.length}>
        {busy === 'enroll' ? 'ভর্তি হচ্ছে…' : 'ভর্তি সংরক্ষণ করুন'}
      </button>
    </form>
  )
}
