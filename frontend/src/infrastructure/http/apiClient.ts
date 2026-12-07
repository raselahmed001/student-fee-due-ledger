import { FieldValidationError } from '../../services/FieldValidationError'

const API_BASE = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:8080').replace(/\/$/, '')

function fieldKey(field: string, path: string) {
  const key = field
    .split('.')
    .map((segment) => segment.charAt(0).toLowerCase() + segment.slice(1))
    .join('.')
  if (key === 'name' && path === '/branches') return 'branchName'
  if (key === 'name' && path === '/programs') return 'programName'
  if (key === 'fee' && path.startsWith('/courses/')) return `fee-${path.slice('/courses/'.length)}`
  return key
}

export async function apiRequest<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${API_BASE}${path}`, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers },
    })
  } catch {
    throw new Error('সার্ভারের সঙ্গে সংযোগ হচ্ছে না। সার্ভার চালু আছে কি না দেখুন।')
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as {
      detail?: string
      title?: string
      errors?: Record<string, string[]>
    } | null
    if (problem?.errors) {
      const fieldErrors = Object.fromEntries(
        Object.entries(problem.errors).map(([field, messages]) => [
          fieldKey(field, path.split('?')[0]),
          messages[0] ?? 'তথ্যটি সঠিক নয়।',
        ]),
      )
      throw new FieldValidationError(
        problem.detail || problem.title || 'তথ্যগুলো যাচাই করুন।',
        fieldErrors,
      )
    }
    throw new Error(problem?.detail || problem?.title || `অনুরোধটি সম্পন্ন হয়নি (${response.status})`)
  }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}
