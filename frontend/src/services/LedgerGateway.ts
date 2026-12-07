import type {
  Branch,
  Collection,
  DueReport,
  EnrollmentInput,
  PaymentInput,
  Program,
  StudentDetail,
  StudentSummary,
} from '../domain/models'

export interface LedgerGateway {
  getBranches(): Promise<Branch[]>
  createBranch(name: string): Promise<void>
  getPrograms(): Promise<Program[]>
  createProgram(name: string, courses: { name: string; fee: number | null }[]): Promise<void>
  updateCourseFee(courseId: string, fee: number | null): Promise<void>
  enrollStudent(input: EnrollmentInput): Promise<{ id: string }>
  getStudents(query?: string): Promise<StudentSummary[]>
  getStudent(studentId: string): Promise<StudentDetail>
  createPayment(studentId: string, input: PaymentInput): Promise<void>
  reversePayment(paymentId: string, reason: string): Promise<void>
  getDueReport(branchId: string): Promise<DueReport>
  getCollection(branchId: string, date: string): Promise<Collection>
}
