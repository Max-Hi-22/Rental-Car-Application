const two = (n: number) => String(n).padStart(2, '0')
export function vietnamNow(now = new Date()): string {
  return new Date(now.getTime() + 7 * 3600000).toISOString().slice(0, 16)
}
export function monthShift(month: string, offset: number): string {
  const [year, number] = month.split('-').map(Number)
  return new Date(Date.UTC(year, number - 1 + offset, 1)).toISOString().slice(0, 7)
}
export function calendarDays(month: string): string[] {
  const [year, number] = month.split('-').map(Number)
  const first = new Date(Date.UTC(year, number - 1, 1))
  const mondayOffset = (first.getUTCDay() + 6) % 7
  return Array.from({ length: 42 }, (_, i) => new Date(Date.UTC(year, number - 1, i - mondayOffset + 1)).toISOString().slice(0, 10))
}
export function calendarValue(day: string, hour: string, minute: string): string | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(day) || !/^\d{1,2}$/.test(hour) || !/^\d{1,2}$/.test(minute)) return null
  const h = Number(hour), m = Number(minute)
  if (h > 23 || m > 59) return null
  const value = `${day}T${two(h)}:${two(m)}`
  const date = new Date(`${value}:00Z`)
  return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 16) === value ? value : null
}
export function calendarLabel(value: string): string {
  if (!value) return 'Chọn ngày, giờ'
  const [date, time] = value.split('T')
  return `${time}, ${date.split('-').reverse().join('/')}`
}

export function shiftMinutes(value: string, minutes: number): string {
  return new Date(new Date(`${value}:00Z`).getTime() + minutes * 60000).toISOString().slice(0, 16)
}

// Match BookingRules: pickup must leave more than 15 minutes for payment;
// rental duration is at least 2 hours and at most 30 days.
export function earliestPickup(now = new Date()): string {
  return vietnamNow(new Date(now.getTime() + 16 * 60000))
}
export function rentalPeriodError(start: string, end: string, now = new Date()): string | null {
  if (!start && !end) return null
  if (!start || !end) return 'Cần nhập cả hai thời điểm.'
  if (!isRentalLocalTime(start) || !isRentalLocalTime(end)) return 'Ngày hoặc giờ không hợp lệ.'
  if (end <= start) return 'Thời điểm trả xe phải sau thời điểm nhận xe.'
  if (start < earliestPickup(now)) return 'Thời điểm nhận xe phải cách hiện tại hơn 15 phút.'
  if (end < shiftMinutes(start, 120)) return 'Thời gian thuê xe tối thiểu là 2 giờ'
  if (end > shiftMinutes(start, 30 * 24 * 60)) return 'Thời gian thuê tối đa 30 ngày.'
  return null
}

export function isRentalLocalTime(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) return false
  return calendarValue(value.slice(0, 10), value.slice(11, 13), value.slice(14, 16)) === value
}

// Carry Vietnam wall-clock values, not browser-local timestamps, between public routes.
export function rentalSearchParams(start: string, end: string): string {
  const params = new URLSearchParams()
  if (isRentalLocalTime(start)) params.set('start', start)
  if (isRentalLocalTime(end)) params.set('end', end)
  return params.size ? `?${params.toString()}` : ''
}
export function readRentalSearchParams(search: string) {
  const params = new URLSearchParams(search)
  const start = params.get('start') ?? '', end = params.get('end') ?? ''
  return { start: isRentalLocalTime(start) ? start : '', end: isRentalLocalTime(end) ? end : '' }
}
