export type PageId = 'students' | 'enrollment' | 'setup' | 'collections' | 'dues'
export type FieldErrors = Record<string, string>
export type AlertMessage = { kind: 'error' | 'success'; message: string }

export type SubmitAction = (
  action: string,
  work: () => Promise<void>,
  success?: string,
) => Promise<void>
