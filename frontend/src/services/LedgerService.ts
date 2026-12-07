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
import type { LedgerGateway } from './LedgerGateway'

export class LedgerService {
  private readonly gateway: LedgerGateway

  constructor(gateway: LedgerGateway) {
    this.gateway = gateway
  }

  getCatalog(): Promise<[Branch[], Program[]]> {
    return Promise.all([this.gateway.getBranches(), this.gateway.getPrograms()])
  }

  createBranch(name: string): Promise<void> {
    return this.gateway.createBranch(name)
  }

  createProgram(name: string, courses: { name: string; fee: number | null }[]): Promise<void> {
    return this.gateway.createProgram(name, courses)
  }

  updateCourseFee(courseId: string, fee: number | null): Promise<void> {
    return this.gateway.updateCourseFee(courseId, fee)
  }

  enrollStudent(input: EnrollmentInput): Promise<{ id: string }> {
    return this.gateway.enrollStudent(input)
  }

  getStudents(query?: string): Promise<StudentSummary[]> {
    return this.gateway.getStudents(query)
  }

  getStudent(studentId: string): Promise<StudentDetail> {
    return this.gateway.getStudent(studentId)
  }

  createPayment(studentId: string, input: PaymentInput): Promise<void> {
    return this.gateway.createPayment(studentId, input)
  }

  reversePayment(paymentId: string, reason: string): Promise<void> {
    return this.gateway.reversePayment(paymentId, reason)
  }

  getDueReport(branchId: string): Promise<DueReport> {
    return this.gateway.getDueReport(branchId)
  }

  getCollection(branchId: string, date: string): Promise<Collection> {
    return this.gateway.getCollection(branchId, date)
  }
}
