const money = new Intl.NumberFormat('bn-BD')
const bangladeshDateTime = new Intl.DateTimeFormat('bn-BD', {
  dateStyle: 'medium',
  timeStyle: 'short',
  timeZone: 'Asia/Dhaka',
})

export function formatMoney(value: number) {
  return `৳ ${money.format(value)}`
}

export function formatCount(value: number) {
  return new Intl.NumberFormat('bn-BD').format(value)
}

export function formatDate(value: string) {
  return bangladeshDateTime.format(new Date(value))
}

export function formatTime(value: string) {
  return new Intl.DateTimeFormat('bn-BD', { timeStyle: 'short', timeZone: 'Asia/Dhaka' }).format(new Date(value))
}

export function formatDateOnly(value: string) {
  const [year, month, day] = value.split('-').map(Number)
  return new Intl.DateTimeFormat('bn-BD', {
    dateStyle: 'long',
    timeZone: 'Asia/Dhaka',
  }).format(new Date(Date.UTC(year, month - 1, day, 12)))
}

export function formatTodayInDhaka() {
  return new Intl.DateTimeFormat('bn-BD', {
    dateStyle: 'full',
    timeZone: 'Asia/Dhaka',
  }).format(new Date())
}

export function todayInDhaka() {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Dhaka',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date())
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? ''
  return `${part('year')}-${part('month')}-${part('day')}`
}

export function dhakaDateTimeToIso(value: string) {
  return new Date(`${value}:00+06:00`).toISOString()
}
