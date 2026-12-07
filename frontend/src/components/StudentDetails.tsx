import { useState } from 'react'
import type { FormEvent } from 'react'
import type { Branch, StudentDetail } from '../domain/models'
import type { LedgerService } from '../services/LedgerService'
import type { FieldErrors, SubmitAction } from '../types/ui'
import { FieldError } from './FieldError'
import { dhakaDateTimeToIso, formatCount, formatDate, formatMoney } from '../utils/formatters'

export function StudentDetails({
  ledger,
  student,
  activeBranch,
  busy,
  submit,
  fieldErrors,
  reload,
  branches,
}: {
  ledger: LedgerService
  student: StudentDetail
  activeBranch: string
  busy: string
  submit: SubmitAction
  fieldErrors: FieldErrors
  reload: () => Promise<void>
  branches: Branch[]
}) {
  const [amount, setAmount] = useState('')
  const [receivedAt, setReceivedAt] = useState('')
  const [reverseId, setReverseId] = useState('')
  const [reason, setReason] = useState('')

  return (
    <div className="detail-stack">
      <section className="panel student-detail-panel">
        <div className="panel-heading">
          <div><p className="eyebrow">শিক্ষার্থীর হিসাব</p><h2>{student.name}</h2><p className="muted">{student.mobile} <span>·</span> {student.programName}</p></div>
          <span className={student.due > 0 ? 'due-pill large' : 'paid-pill large'}>{student.due > 0 ? 'বকেয়া ' : 'পরিশোধিত '}{formatMoney(Math.abs(student.due))}</span>
        </div>
        <div className="summary-cards">
          <div><span>মোট প্রদেয়</span><strong>{formatMoney(student.totalPayable)}</strong></div>
          <div><span>মোট জমা</span><strong>{formatMoney(student.totalPaid)}</strong></div>
          <div><span>ভর্তির শাখা</span><strong>{student.enrolledBranchName}</strong></div>
        </div>
        <div className="section-title"><h3>কোর্স অনুযায়ী ফি</h3><span>{formatCount(student.discountPercent)}% ছাড়</span></div>
        <div className="breakdown-table">
          <div className="breakdown-row breakdown-head"><span>কোর্স</span><span>ফি</span><span>ছাড়</span><span>প্রদেয়</span></div>
          {student.courses.map((course) => <div className="breakdown-row" key={course.courseName}><span>{course.courseName}</span><span>{formatMoney(course.fee)}</span><span className="discount-text">− {formatMoney(course.discount)}</span><strong>{formatMoney(course.payable)}</strong></div>)}
          <div className="breakdown-row breakdown-total"><strong>মোট</strong><strong>{formatMoney(student.totalFee)}</strong><strong className="discount-text">− {formatMoney(student.totalDiscount)}</strong><strong>{formatMoney(student.totalPayable)}</strong></div>
        </div>
      </section>

      <form className="panel payment-form" noValidate onSubmit={(event: FormEvent) => {
        event.preventDefault()
        void submit(`payment-${student.id}`, async () => {
          await ledger.createPayment(student.id, {
            branchId: activeBranch,
            amount: Number(amount),
            receivedAt: receivedAt ? dhakaDateTimeToIso(receivedAt) : null,
          })
          setAmount('')
          setReceivedAt('')
          await reload()
        }, 'টাকা জমা নেওয়া হয়েছে; রসিদ তৈরি হয়েছে।')
      }}>
        <div className="panel-heading"><div><p className="eyebrow">টাকা জমা</p><h2>টাকা গ্রহণ করুন</h2></div><span className="due-pill">বকেয়া {formatMoney(student.due)}</span></div>
        <div className="payment-fields">
          <label>জমার অঙ্ক (৳)<input required type="number" min="1" max={student.due} step="1" aria-invalid={Boolean(fieldErrors.amount)} value={amount} onChange={(event) => setAmount(event.target.value)} placeholder="যেমন: ৫০০০" /><FieldError message={fieldErrors.amount} /></label>
          <label>টাকা নেওয়ার সময় <span className="optional">ঐচ্ছিক · বাংলাদেশ সময়</span><input type="datetime-local" aria-invalid={Boolean(fieldErrors.receivedAt)} value={receivedAt} onChange={(event) => setReceivedAt(event.target.value)} /><FieldError message={fieldErrors.receivedAt} /></label>
        </div>
        <p className="cashier-note">নির্বাচিত শাখায় টাকা জমা হবে: <strong>{branches.find((branch) => branch.id === activeBranch)?.name ?? 'শাখা নির্বাচন করুন'}</strong></p>
        <button className="primary-button" disabled={busy === `payment-${student.id}` || !activeBranch || student.due <= 0}>
          {busy === `payment-${student.id}` ? 'জমা নেওয়া হচ্ছে…' : 'টাকা জমা নিন ও রসিদ তৈরি করুন'}
        </button>
      </form>

      <section className="panel payment-history">
        <div className="panel-heading"><div><p className="eyebrow">লেনদেনের ইতিহাস</p><h2>জমা ও বাতিলের তথ্য</h2></div><span className="count-badge">{formatCount(student.payments.length)}টি</span></div>
        {student.payments.length === 0 && <p className="muted">এখনো কোনো টাকা জমা হয়নি।</p>}
        {student.payments.map((payment) => (
          <div className={`payment-record ${payment.reversedAt ? 'reversed' : ''}`} key={payment.id}>
            <div className="payment-record-main">
              <span className="receipt-mark">{payment.reversedAt ? '↶' : '৳'}</span>
              <div><strong>{formatMoney(payment.amount)} <small>রসিদ নং {payment.receiptNumber}</small></strong><span>{payment.branchName} · {formatDate(payment.receivedAt)}</span>
                {payment.reversedAt && <span className="reversal-note">{formatDate(payment.reversedAt)}-এ বাতিল · কারণ: {payment.reversalReason}</span>}
              </div>
              {!payment.reversedAt && (
                <button className="danger-outline" type="button" onClick={() => { setReverseId(reverseId === payment.id ? '' : payment.id); setReason('') }}>জমা বাতিল</button>
              )}
            </div>
            {!payment.reversedAt && reverseId === payment.id && (
              <form className="reverse-form" noValidate onSubmit={(event: FormEvent) => {
                event.preventDefault()
                void submit(`reverse-${payment.id}`, async () => {
                  await ledger.reversePayment(payment.id, reason)
                  setReverseId('')
                  await reload()
                }, 'জমাটি বাতিল হয়েছে; লেনদেনের ইতিহাস সংরক্ষিত।')
              }}>
                <label>বাতিলের কারণ<input required maxLength={500} aria-invalid={Boolean(fieldErrors.reason)} value={reason} onChange={(event) => setReason(event.target.value)} placeholder="যেমন: ভুল অঙ্কে টাকা নেওয়া হয়েছে" /><FieldError message={fieldErrors.reason} /></label>
                <button className="danger-button" disabled={busy === `reverse-${payment.id}`}>{busy === `reverse-${payment.id}` ? 'বাতিল হচ্ছে…' : 'কারণসহ বাতিল নিশ্চিত করুন'}</button>
              </form>
            )}
          </div>
        ))}
      </section>
    </div>
  )
}
