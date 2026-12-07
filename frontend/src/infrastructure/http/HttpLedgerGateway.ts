import type {
  Branch,
  Collection,
  DueReport,
  EnrollmentInput,
  PaymentInput,
  Program,
  StudentDetail,
  StudentSummary,
} from '../../domain/models'
import type { LedgerGateway } from '../../services/LedgerGateway'
import { apiRequest } from './apiClient'

export class HttpLedgerGateway implements LedgerGateway {
  getBranches(): Promise<Branch[]> {
    return apiRequest('/branches')
  }

  async createBranch(name: string): Promise<void> {
    await apiRequest('/branches', { method: 'POST', body: JSON.stringify({ name }) })
  }

  getPrograms(): Promise<Program[]> {
    return apiRequest('/programs')
  }

  async createProgram(name: string, courses: { name: string; fee: number | null }[]): Promise<void> {
    await apiRequest('/programs', { method: 'POST', body: JSON.stringify({ name, courses }) })
  }

  async updateCourseFee(courseId: string, fee: number | null): Promise<void> {
    await apiRequest(`/courses/${courseId}`, { method: 'PATCH', body: JSON.stringify({ fee }) })
  }

  enrollStudent(input: EnrollmentInput): Promise<{ id: string }> {
    return apiRequest('/students', { method: 'POST', body: JSON.stringify(input) })
  }

  getStudents(query = ''): Promise<StudentSummary[]> {
    return apiRequest(`/students${query ? `?q=${encodeURIComponent(query)}` : ''}`)
  }

  getStudent(studentId: string): Promise<StudentDetail> {
    return apiRequest(`/students/${studentId}`)
  }

  async createPayment(studentId: string, input: PaymentInput): Promise<void> {
    await apiRequest(`/students/${studentId}/payments`, { method: 'POST', body: JSON.stringify(input) })
  }

  async reversePayment(paymentId: string, reason: string): Promise<void> {
    await apiRequest(`/payments/${paymentId}/reversal`, { method: 'POST', body: JSON.stringify({ reason }) })
  }

  getDueReport(branchId: string): Promise<DueReport> {
    return apiRequest(`/branches/${branchId}/due-report`)
  }

  getCollection(branchId: string, date: string): Promise<Collection> {
    return apiRequest(`/branches/${branchId}/collections?date=${encodeURIComponent(date)}`)
  }
}
