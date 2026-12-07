export function StudentSearch({
  value,
  onChange,
}: {
  value: string
  onChange: (value: string) => void
}) {
  return (
    <div className="search-control" role="search">
      <span className="search-icon" aria-hidden="true">⌕</span>
      <input
        type="search"
        aria-label="শিক্ষার্থীর নাম বা মোবাইল নম্বর দিয়ে খুঁজুন"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        placeholder="নাম বা মোবাইল নম্বর লিখে খুঁজুন"
      />
      {value && (
        <button
          className="clear-search"
          type="button"
          aria-label="অনুসন্ধান মুছুন"
          onClick={() => onChange('')}
        >
          ×
        </button>
      )}
    </div>
  )
}
