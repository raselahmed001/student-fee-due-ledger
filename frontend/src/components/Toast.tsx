import type { AlertMessage } from '../types/ui'

export function Toast({
  alert,
  onClose,
}: {
  alert: AlertMessage | null
  onClose: () => void
}) {
  if (!alert) return null

  return (
    <div className={`toast ${alert.kind}`} role={alert.kind === 'error' ? 'alert' : 'status'} aria-live="polite">
      <span>{alert.kind === 'error' ? 'সমস্যা' : 'সম্পন্ন'}</span>
      <p>{alert.message}</p>
      <button type="button" aria-label="বার্তা বন্ধ করুন" onClick={onClose}>×</button>
    </div>
  )
}
