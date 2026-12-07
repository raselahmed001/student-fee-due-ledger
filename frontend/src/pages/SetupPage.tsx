import { useState } from 'react'
import type { FormEvent } from 'react'
import type { Branch, CourseDraft, Program } from '../domain/models'
import type { LedgerService } from '../services/LedgerService'
import type { FieldErrors, SubmitAction } from '../types/ui'
import { FieldError } from '../components/FieldError'
import { formatMoney, formatCount } from '../utils/formatters'

export function SetupPage({
  ledger,
  branches,
  programs,
  busy,
  submit,
  fieldErrors,
  refreshCatalog,
}: {
  ledger: LedgerService
  branches: Branch[]
  programs: Program[]
  busy: string
  submit: SubmitAction
  fieldErrors: FieldErrors
  refreshCatalog: () => Promise<void>
}) {
  const [branchName, setBranchName] = useState('')
  const [programName, setProgramName] = useState('')
  const [courseDrafts, setCourseDrafts] = useState<CourseDraft[]>([{ name: '', fee: '' }])
  const [feeDrafts, setFeeDrafts] = useState<Record<string, string>>({})

  function updateCourse(index: number, patch: Partial<CourseDraft>) {
    setCourseDrafts((items) => items.map((item, current) => current === index ? { ...item, ...patch } : item))
  }

  return (
    <section className="setup-grid">
      <form className="panel form-panel" noValidate onSubmit={(event: FormEvent) => {
        event.preventDefault()
        void submit('branch', async () => {
          await ledger.createBranch(branchName)
          setBranchName('')
          await refreshCatalog()
        }, 'নতুন শাখা তৈরি হয়েছে।')
      }}>
        <div className="panel-heading"><div><p className="eyebrow">প্রাথমিক সেটআপ</p><h2>শাখা তৈরি</h2></div><span className="step-number">০১</span></div>
        <label>শাখার নাম<input required maxLength={120} aria-invalid={Boolean(fieldErrors.branchName)} value={branchName} onChange={(event) => setBranchName(event.target.value)} placeholder="যেমন: ঢাকা - ধানমন্ডি" /><FieldError message={fieldErrors.branchName} /></label>
        <button className="primary-button" disabled={busy === 'branch'}>{busy === 'branch' ? 'তৈরি হচ্ছে…' : 'শাখা যোগ করুন'}</button>
        <div className="setup-list">
          {branches.map((branch) => <span className="setup-chip" key={branch.id}>{branch.name}<b>{formatCount(branch.branchCode).padStart(2, '০')}</b></span>)}
          {branches.length === 0 && <p className="muted">এখনো কোনো শাখা নেই।</p>}
        </div>
      </form>

      <form className="panel form-panel" noValidate onSubmit={(event: FormEvent) => {
        event.preventDefault()
        void submit('program', async () => {
          await ledger.createProgram(
            programName,
            courseDrafts.map((course) => ({
              name: course.name,
              fee: course.fee.trim() ? Number(course.fee) : null,
            })),
          )
          setProgramName('')
          setCourseDrafts([{ name: '', fee: '' }])
          await refreshCatalog()
        }, 'প্রশিক্ষণ কর্মসূচি ও কোর্স তৈরি হয়েছে।')
      }}>
        <div className="panel-heading"><div><p className="eyebrow">কোর্সের তালিকা</p><h2>প্রশিক্ষণ কর্মসূচি তৈরি</h2></div><span className="step-number">০২</span></div>
        <label>প্রশিক্ষণ কর্মসূচির নাম<input required maxLength={160} aria-invalid={Boolean(fieldErrors.programName)} value={programName} onChange={(event) => setProgramName(event.target.value)} placeholder="যেমন: ওয়েব ডেভেলপমেন্ট - বসন্ত ২০২৭" /><FieldError message={fieldErrors.programName} /></label>
        <div className="field-label">কোর্স ও ফি</div>
        <FieldError message={fieldErrors.courses} />
        {courseDrafts.map((course, index) => (
          <div className="course-draft" key={index}>
            <label className="course-draft-field">
              <span className="sr-only">কোর্সের নাম</span>
              <input aria-label={`${formatCount(index + 1)} নম্বর কোর্সের নাম`} aria-invalid={Boolean(fieldErrors[`courses[${index}].name`])} required maxLength={120} value={course.name} onChange={(event) => updateCourse(index, { name: event.target.value })} placeholder="কোর্সের নাম" />
              <FieldError message={fieldErrors[`courses[${index}].name`]} />
            </label>
            <label className="course-draft-field">
              <span className="sr-only">কোর্সের ফি</span>
              <input aria-label={`${formatCount(index + 1)} নম্বর কোর্সের ফি`} aria-invalid={Boolean(fieldErrors[`courses[${index}].fee`])} required type="number" min="0" step="1" value={course.fee} onChange={(event) => updateCourse(index, { fee: event.target.value })} placeholder="ফি ৳" />
              <FieldError message={fieldErrors[`courses[${index}].fee`]} />
            </label>
            {courseDrafts.length > 1 && <button className="icon-button" type="button" aria-label="কোর্স সরান" onClick={() => setCourseDrafts((items) => items.filter((_, current) => current !== index))}>×</button>}
          </div>
        ))}
        <button className="text-button" type="button" onClick={() => setCourseDrafts((items) => [...items, { name: '', fee: '' }])}>＋ আরেকটি কোর্স যোগ করুন</button>
        <button className="primary-button" disabled={busy === 'program'}>{busy === 'program' ? 'তৈরি হচ্ছে…' : 'প্রশিক্ষণ কর্মসূচি সংরক্ষণ করুন'}</button>
      </form>

      <div className="panel form-panel catalog-panel">
        <div className="panel-heading"><div><p className="eyebrow">বর্তমান ফি</p><h2>কোর্সের ফি পরিবর্তন</h2></div><span className="step-number">০৩</span></div>
        {programs.length === 0 && <p className="muted">কোর্স যোগ হলে এখানে দেখা যাবে।</p>}
        {programs.map((program) => (
          <div className="catalog-program" key={program.id}>
            <h3>{program.name}</h3>
            {program.courses.map((course) => (
              <form className="fee-row" noValidate key={course.id} onSubmit={(event: FormEvent) => {
                event.preventDefault()
                const draft = feeDrafts[course.id]
                const fee = draft === undefined ? course.fee : draft.trim() ? Number(draft) : null
                void submit(`fee-${course.id}`, async () => {
                  await ledger.updateCourseFee(course.id, fee)
                  await refreshCatalog()
                }, 'কোর্সের ফি হালনাগাদ হয়েছে।')
              }}>
                <span>{course.name}<small>বর্তমান {formatMoney(course.fee)}</small></span>
                <label className="fee-control">
                  <span className="sr-only">{course.name}-এর নতুন ফি</span>
                  <input aria-label={`${course.name}-এর নতুন ফি`} aria-invalid={Boolean(fieldErrors[`fee-${course.id}`])} type="number" min="0" step="1" value={feeDrafts[course.id] ?? String(course.fee)} onChange={(event) => setFeeDrafts((current) => ({ ...current, [course.id]: event.target.value }))} />
                  <FieldError message={fieldErrors[`fee-${course.id}`]} />
                </label>
                <button className="small-button" disabled={busy === `fee-${course.id}`}>পরিবর্তন</button>
              </form>
            ))}
          </div>
        ))}
      </div>
    </section>
  )
}
