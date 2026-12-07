import { useCallback, useEffect, useState } from 'react'
import { FieldValidationError } from '../services/FieldValidationError'
import type { AlertMessage, FieldErrors, SubmitAction } from '../types/ui'

export function useFormSubmission() {
  const [alert, setAlert] = useState<AlertMessage | null>(null)
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [busy, setBusy] = useState('')

  useEffect(() => {
    if (!alert) return
    const timer = window.setTimeout(() => setAlert(null), 4500)
    return () => window.clearTimeout(timer)
  }, [alert])

  const submit: SubmitAction = useCallback(async (action, work, success) => {
    setBusy(action)
    setAlert(null)
    setFieldErrors({})
    try {
      await work()
      if (success) setAlert({ kind: 'success', message: success })
    } catch (error) {
      if (error instanceof FieldValidationError) {
        setFieldErrors(error.fieldErrors)
        if (Object.keys(error.fieldErrors).length === 0) {
          setAlert({ kind: 'error', message: error.message })
        }
      } else {
        setAlert({
          kind: 'error',
          message: error instanceof Error ? error.message : 'কাজটি সম্পন্ন করা যায়নি।',
        })
      }
    } finally {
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
