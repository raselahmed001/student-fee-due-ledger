export type Branch = { id: string; name: string; branchCode: number }
export type Course = { id: string; name: string; fee: number }
export type Program = { id: string; name: string; courses: Course[] }
export type StudentSummary = {
  id: string
  name: string
  mobile: string
  programName: string
  totalPayable: number
  totalPaid: number
  due: number
}
export type Payment = {
  id: string
  branchId: string
  branchName: string
  amount: number
  receiptNumber: string
  receivedAt: string
  reversalReason: string | null
  reversedAt: string | null
}
export type StudentDetail = StudentSummary & {
  enrolledBranchName: string
  discountPercent: number
  totalFee: number
  totalDiscount: number
  courses: { courseName: string; fee: number; discount: number; payable: number }[]
  payments: Payment[]
}
export type Collection = {
  branchName: string
  date: string
  paymentCount: number
  paymentsReceived: number
  reversalCount: number
  reversedAmount: number
  netCollection: number
  entries: {
    type: string
    receiptNumber: string
    studentName: string
    amount: number
    occurredAt: string
    reason: string | null
  }[]
}
export type DueReport = {
  branchName: string
  studentCount: number
  totalPayable: number
  totalPaid: number
  totalDue: number
  programs: {
    programId: string
    programName: string
    studentCount: number
    totalPayable: number
    totalPaid: number
    totalDue: number
  }[]
}
export type CourseDraft = { name: string; fee: string }

export type EnrollmentInput = {
  name: string
  mobile: string
  branchId: string
  programId: string
  courseIds: string[]
  discountPercent: number
}

export type PaymentInput = {
  branchId: string
  amount: number
  receivedAt: string | null
}
