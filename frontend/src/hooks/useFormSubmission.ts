import { useCallback, useEffect, useRef, useState } from 'react'
import { FieldValidationError } from '../services/FieldValidationError'
import type { AlertMessage, FieldErrors, SubmitAction } from '../types/ui'

export function useFormSubmission() {
  const [alert, setAlert] = useState<AlertMessage | null>(null)
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [busy, setBusy] = useState('')
  const inFlight = useRef(new Set<string>())

  useEffect(() => {
    // Errors stay until the user closes them; only success messages fade out.
    if (!alert || alert.kind === 'error') return
    const timer = window.setTimeout(() => setAlert(null), 4500)
    return () => window.clearTimeout(timer)
  }, [alert])

  const submit: SubmitAction = useCallback(async (action, work, success) => {
    // `busy` holds one action at a time, so a second click is blocked here as well.
    if (inFlight.current.has(action)) return
    inFlight.current.add(action)
    setBusy(action)
    setAlert(null)
    setFieldErrors({})
    try {
      await work()
      if (success) setAlert({ kind: 'success', message: success })
    } catch (error) {
      if (error instanceof FieldValidationError) {
        setFieldErrors(error.fieldErrors)
        // Always show a message too: some server fields have no input on the current screen.
        setAlert({ kind: 'error', message: Object.values(error.fieldErrors)[0] ?? error.message })
      } else {
        setAlert({
          kind: 'error',
          message: error instanceof Error ? error.message : 'কাজটি সম্পন্ন করা যায়নি।',
        })
      }
    } finally {
      inFlight.current.delete(action)
      setBusy('')
    }
  }, [])

  const clearFormErrors = useCallback(() => setFieldErrors({}), [])
  const showError = useCallback((message: string) => {
    setAlert({ kind: 'error', message })
  }, [])

  return {
    alert,
    busy,
    clearAlert: () => setAlert(null),
    clearFormErrors,
    fieldErrors,
    setAlert,
    showError,
    submit,
  }
}
