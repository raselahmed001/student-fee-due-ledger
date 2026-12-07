import type { PageId } from '../types/ui'

const links: [PageId, string, string][] = [
  ['students', 'শিক্ষার্থীর তালিকা', '▤'],
  ['enrollment', 'নতুন ভর্তি', '＋'],
  ['setup', 'প্রাথমিক সেটআপ', '⚙'],
  ['collections', 'দৈনিক আদায়', '৳'],
  ['dues', 'বকেয়া প্রতিবেদন', '▦'],
]

export function Sidebar({
  page,
  onNavigate,
  open,
}: {
  page: PageId
  onNavigate: (page: PageId) => void
  open: boolean
}) {
  return (
    <aside className={open ? 'sidebar open' : 'sidebar'}>
      <nav className="side-nav" aria-label="প্রধান কাজ">
        {links.map(([id, label, icon]) => (
          <button
            key={id}
            className={page === id ? 'side-nav-item active' : 'side-nav-item'}
            aria-current={page === id ? 'page' : undefined}
            onClick={() => onNavigate(id)}
          >
            <span aria-hidden="true">{icon}</span>{label}
          </button>
        ))}
      </nav>
      <p className="sidebar-note">শিক্ষার্থী ফি ও বকেয়া খাতা<br /><span>হিসাব রাখুন, তথ্য সুরক্ষিত রাখুন</span></p>
    </aside>
  )
}
