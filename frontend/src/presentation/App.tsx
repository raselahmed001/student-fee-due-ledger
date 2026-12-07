import { useCallback, useEffect, useRef, useState } from 'react'
import type {
  Branch,
  Collection,
  Program,
  StudentDetail,
  StudentSummary,
} from '../domain/models'
import type { LedgerService } from '../services/LedgerService'
import { useFormSubmission } from '../hooks/useFormSubmission'
import type { PageId } from '../types/ui'
import { CollectionsPage } from '../pages/CollectionsPage'
import { DueReportPage } from '../pages/DueReportPage'
import { EnrollmentPage } from '../pages/EnrollmentPage'
import { SetupPage } from '../pages/SetupPage'
import { StudentsPage } from '../pages/StudentsPage'
import { FieldError } from '../components/FieldError'
import { Sidebar } from '../components/Sidebar'
import { Toast } from '../components/Toast'
import { formatCount, formatTodayInDhaka, todayInDhaka } from '../utils/formatters'
import './App.css'

function App({ ledger }: { ledger: LedgerService }) {
  const [branches, setBranches] = useState<Branch[]>([])
  const [programs, setPrograms] = useState<Program[]>([])
  const [activeBranch, setActiveBranch] = useState('')
  const [page, setPage] = useState<PageId>('students')
  const [sidebarOpen, setSidebarOpen] = useState(false)
  const [students, setStudents] = useState<StudentSummary[]>([])
  const [search, setSearch] = useState('')
  const [selectedStudent, setSelectedStudent] = useState<StudentDetail | null>(null)
  const [loadingStudent, setLoadingStudent] = useState(false)
  const [loadError, setLoadError] = useState('')
  const [collectionDate, setCollectionDate] = useState(todayInDhaka)
  const [collection, setCollection] = useState<Collection | null>(null)
  const { alert, busy, clearAlert, clearFormErrors, fieldErrors, setAlert, showError, submit } = useFormSubmission()

  // Only the newest request may update the screen, so a slow reply cannot show the wrong student.
  const latestStudentRequest = useRef(0)
  const latestListRequest = useRef(0)

  const refreshCatalog = useCallback(async () => {
    const [branchData, programData] = await ledger.getCatalog()
    setBranches(branchData)
    setPrograms(programData)
    setActiveBranch((current) => current || branchData[0]?.id || '')
  }, [ledger])

  const refreshStudents = useCallback(async (query = search) => {
    const request = ++latestListRequest.current
    try {
      const result = await ledger.getStudents(query.trim())
      if (request !== latestListRequest.current) return
      setStudents(result)
      setLoadError('')
    } catch (error) {
      if (request === latestListRequest.current) {
        setStudents([])
        setLoadError(error instanceof Error ? error.message : 'শিক্ষার্থীর তালিকা লোড করা যায়নি।')
      }
      throw error
    }
  }, [ledger, search])

  const openStudent = useCallback(async (id: string) => {
    const request = ++latestStudentRequest.current
    setLoadingStudent(true)
    setSelectedStudent((current) => current?.id === id ? current : null)
    try {
      const student = await ledger.getStudent(id)
      if (request === latestStudentRequest.current) setSelectedStudent(student)
    } catch (error) {
      if (request === latestStudentRequest.current) showError(error instanceof Error ? error.message : 'শিক্ষার্থীর হিসাব লোড করা যায়নি।')
    } finally {
      if (request === latestStudentRequest.current) setLoadingStudent(false)
    }
  }, [ledger, showError])

  // Also reloads branches and programs (missing if the server was down when the page opened) and the
  // open account, which another cashier may have changed.
  async function reloadAll() {
    await Promise.all([refreshCatalog(), refreshStudents()])
    if (selectedStudent) setSelectedStudent(await ledger.getStudent(selectedStudent.id))
  }

  useEffect(() => {
    let active = true
    async function loadInitialData() {
      try {
        await refreshCatalog()
      } catch (error) {
        if (active) setAlert({ kind: 'error', message: error instanceof Error ? error.message : 'তথ্য লোড করা যায়নি।' })
      }
    }
    void loadInitialData()
    return () => { active = false }
  }, [refreshCatalog, setAlert])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void refreshStudents().catch((error: unknown) => {
        showError(error instanceof Error ? error.message : 'শিক্ষার্থীর তালিকা লোড করা যায়নি।')
      })
    }, 250)
    return () => window.clearTimeout(timer)
  }, [search, refreshStudents, showError])

  async function loadCollection() {
    if (!activeBranch) {
      showError('আগে একটি শাখা তৈরি করে নির্বাচন করুন।')
      return
    }
    await submit('collection', async () => {
      setCollection(await ledger.getCollection(activeBranch, collectionDate))
    })
  }

  function navigate(nextPage: PageId) {
    setPage(nextPage)
    clearAlert()
    clearFormErrors()
    setSidebarOpen(false)
  }

  async function finishEnrollment(id: string) {
    await Promise.all([refreshCatalog(), refreshStudents()])
    await openStudent(id)
    setPage('students')
  }

  return (
    <div className="app-shell">
      <header className="topbar">
        <button className="menu-toggle" type="button" aria-label="প্রধান মেনু খুলুন" aria-expanded={sidebarOpen} onClick={() => setSidebarOpen((open) => !open)}>☰</button>
        <div className="brand">
          <span className="brand-mark">হি</span>
          <span><strong>শিক্ষার্থী হিসাবখাতা</strong><small>ফি ও বকেয়া ব্যবস্থাপনা</small></span>
        </div>
        <label className="branch-picker">
          <span>আপনার শাখা</span>
          <select value={activeBranch} onChange={(event) => { setActiveBranch(event.target.value); setCollection(null) }}>
            <option value="">শাখা নির্বাচন করুন</option>
            {branches.map((branch) => (
              <option key={branch.id} value={branch.id}>{branch.name} · {formatCount(branch.branchCode).padStart(2, '০')}</option>
            ))}
          </select>
          <FieldError message={fieldErrors.branchId} />
        </label>
      </header>

      <div className="workspace">
        <Sidebar page={page} onNavigate={navigate} open={sidebarOpen} />
        {sidebarOpen && <button className="drawer-backdrop" type="button" aria-label="মেনু বন্ধ করুন" onClick={() => setSidebarOpen(false)} />}
        <main>
          <section className="welcome">
            <div>
              <p className="eyebrow">প্রশিক্ষণ কেন্দ্র · হিসাব</p>
              <h1>শিক্ষার্থীর ফি ও বকেয়ার হিসাব</h1>
              <p className="welcome-copy">ভর্তি, টাকা জমা ও আদায়ের হিসাব এক জায়গায়।</p>
            </div>
            <div className="welcome-date"><span>আজকের তারিখ</span><strong>{formatTodayInDhaka()}</strong></div>
          </section>

          <Toast alert={alert} onClose={clearAlert} />

          {page === 'setup' && (
            <SetupPage
              ledger={ledger}
              branches={branches}
              programs={programs}
              busy={busy}
              submit={submit}
              fieldErrors={fieldErrors}
              refreshCatalog={refreshCatalog}
            />
          )}
          {page === 'enrollment' && (
            <EnrollmentPage
              ledger={ledger}
              branches={branches}
              programs={programs}
              activeBranch={activeBranch}
              busy={busy}
              submit={submit}
              fieldErrors={fieldErrors}
              onEnrolled={finishEnrollment}
            />
          )}
          {page === 'students' && (
            <StudentsPage
              ledger={ledger}
              students={students}
              search={search}
              onSearchChange={setSearch}
              selectedStudent={selectedStudent}
              loadingStudent={loadingStudent}
              onOpenStudent={openStudent}
              onRefreshStudents={refreshStudents}
              onReload={reloadAll}
              loadError={loadError}
              activeBranch={activeBranch}
              branches={branches}
              busy={busy}
              submit={submit}
              fieldErrors={fieldErrors}
            />
          )}
          {page === 'collections' && (
            <CollectionsPage
              date={collectionDate}
              setDate={(date) => { setCollectionDate(date); setCollection(null) }}
              collection={collection}
              busy={busy}
              onLoad={loadCollection}
            />
          )}

          {page === 'dues' && <DueReportPage key={activeBranch} ledger={ledger} branchId={activeBranch} busy={busy} submit={submit} />}

          <footer>শিক্ষার্থী ফি ও বকেয়া খাতা <span>·</span> সময়: বাংলাদেশ</footer>
        </main>
      </div>
    </div>
  )
}

export default App
