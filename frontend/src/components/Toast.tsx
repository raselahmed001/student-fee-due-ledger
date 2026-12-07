import type { AlertMessage } from '../types/ui'

export function Toast({
  alert,
  onClose,
}: {
  alert: AlertMessage | null
  onClose: () => void
}) {
  if (!alert) return null

  const isError = alert.kind === 'error'
  return (
    <div className={`toast ${alert.kind}`} key={alert.message} role={isError ? 'alert' : 'status'}>
      <span className="toast-icon" aria-hidden="true">{isError ? '!' : '✓'}</span>
      <div>
        <strong>{isError ? 'সমস্যা হয়েছে' : 'সম্পন্ন'}</strong>
        <p>{alert.message}</p>
      </div>
      <button type="button" aria-label="বার্তা বন্ধ করুন" onClick={onClose}>×</button>
      {/* The bar is also the timer: it pauses with the animation while the pointer is over the toast. */}
      <i className="toast-timer" onAnimationEnd={onClose} />
    </div>
  )
}
