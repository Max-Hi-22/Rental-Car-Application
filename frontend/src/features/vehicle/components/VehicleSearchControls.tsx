import { useEffect, useId, useRef, useState } from 'react'
import type { RefObject } from 'react'
import { calendarDays, calendarLabel, calendarValue, monthShift, vietnamNow, calendarLowerBound, calendarInitialValue } from '../vehicleSearchCalendar'
import type { CalendarTimeMode } from '../vehicleSearchCalendar'
import '../pages/vehicleSearch.css'

type Choice = { value: string; label: string }

function usePopup(root: RefObject<HTMLDivElement | null>, trigger: RefObject<HTMLButtonElement | null>) {
  const [open, setOpen] = useState(false)
  const id = useId()
  useEffect(() => {
    if (!open) return
    function outside(event: PointerEvent) {
      if (!root.current?.contains(event.target as Node)) setOpen(false)
    }
    function escape(event: KeyboardEvent) {
      if (event.key === 'Escape') { setOpen(false); trigger.current?.focus() }
    }
    document.addEventListener('pointerdown', outside)
    document.addEventListener('keydown', escape)
    return () => {
      document.removeEventListener('pointerdown', outside)
      document.removeEventListener('keydown', escape)
    }
  }, [open, root, trigger])
  return { open, setOpen, id, close: () => { setOpen(false); trigger.current?.focus() } }
}

function Chevron({ up = false }: { up?: boolean }) {
  return <svg aria-hidden="true" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"><path d={up ? 'm6 15 6-6 6 6' : 'm6 9 6 6 6-6'}/></svg>
}

export function SearchChoice({ label, value, choices, onChange, variant = 'chip', disabled = false, searchable = false, hint }: {
  label: string; value: string; choices: Choice[]; onChange: (value: string) => void; variant?: 'chip' | 'glass' | 'sort' | 'field'; disabled?: boolean; searchable?: boolean; hint?: string
}) {
  const root = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const popup = usePopup(root, trigger)
  const [query, setQuery] = useState('')
  const current = choices.find(item => item.value === value)?.label ?? value
  const visible = choices.filter(item => !item.value || item.label.toLocaleLowerCase('vi').includes(query.toLocaleLowerCase('vi').trim()))
  return <div ref={root} className={`vs-choice vs-choice-${variant} ${popup.open ? 'vs-choice-open' : ''}`}>
    <button ref={trigger} type="button" className={variant === 'chip' || variant === 'sort' ? 'vs-chip vs-choice-trigger' : 'vs-choice-trigger'} aria-label={`${label}: ${current}`} aria-expanded={popup.open} aria-controls={popup.open ? popup.id : undefined} disabled={disabled} onClick={() => { setQuery(''); popup.setOpen(!popup.open) }}>
      <span className="vs-choice-text"><span className="vs-control-label">{label}{variant === 'chip' || variant === 'sort' ? ': ' : ''}</span><strong>{current}</strong></span><Chevron up={popup.open}/>
    </button>
    {popup.open && <div id={popup.id} role="group" aria-label={label} className="vs-popover vs-choice-menu">
      {hint && <p className="vs-popup-hint">{hint}</p>}
      {searchable && <input aria-label={`Tìm ${label.toLowerCase()}`} className="vs-popup-search" placeholder="Tìm trong danh sách..." value={query} onChange={event => setQuery(event.target.value)} onKeyDown={event => { if (event.key === 'Enter') event.preventDefault() }}/>}
      <div className="vs-choice-list">{visible.map(item => <button key={item.value} type="button" aria-pressed={item.value === value} className={item.value === value ? 'vs-option-selected' : ''} onClick={() => { onChange(item.value); popup.close() }}><span>{item.label}</span>{item.value === value && <span aria-hidden="true">✓</span>}</button>)}</div>
      {visible.length === 0 && <p className="vs-popup-hint">Không tìm thấy lựa chọn.</p>}
    </div>}
  </div>
}

const weekdays = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN']
// Shared month/year navigation also supports historical dates (e.g. date of birth).
function CalendarHeading({ month, lower = '', upper = '', onChange }: { month: string; lower?: string; upper?: string; onChange: (month: string) => void }) {
  const first = lower ? lower.slice(0, 7) : '0001-01'
  const last = upper ? upper.slice(0, 7) : '9999-12'
  function jump(value: string) {
    if (!/^\d{4}-\d{2}$/.test(value)) return
    onChange(value < first ? first : value > last ? last : value)
  }
  return <div className="vs-calendar-heading"><button type="button" aria-label="Tháng trước" disabled={month <= first} onClick={() => jump(monthShift(month, -1))}>‹</button>
    <div className="vs-calendar-jump"><select aria-label="Tháng" value={month.slice(5)} onChange={e => jump(`${month.slice(0, 4)}-${e.target.value}`)}>{Array.from({ length: 12 }, (_, index) => String(index + 1).padStart(2, '0')).map(m => <option key={m} value={m}>Tháng {Number(m)}</option>)}</select><input key={month.slice(0, 4)} aria-label="Năm" inputMode="numeric" maxLength={4} defaultValue={month.slice(0, 4)} onBlur={e => { const year = e.target.value.trim(); if (/^\d{4}$/.test(year) && Number(year) > 0) jump(`${year}-${month.slice(5)}`); else e.target.value = month.slice(0, 4) }} onKeyDown={e => { if (e.key === 'Enter') { e.preventDefault(); e.currentTarget.blur() } }}/></div>
    <button type="button" aria-label="Tháng sau" disabled={month >= last} onClick={() => jump(monthShift(month, 1))}>›</button></div>
}

export function SearchDateTime({ label, value, onChange, min = '', max = '', disabled = false, minimumHint, mode = 'rental' }: {
  label: string; value: string; onChange: (value: string) => void; min?: string; max?: string; disabled?: boolean; minimumHint?: string; mode?: CalendarTimeMode
}) {
  const root = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const popup = usePopup(root, trigger)
  const [month, setMonth] = useState(''), [day, setDay] = useState(''), [hour, setHour] = useState(''), [minute, setMinute] = useState('')
  const [earliest, setEarliest] = useState('')
  function openPicker() {
    if (popup.open) { popup.close(); return }
    const lower = calendarLowerBound(mode, min)
    const initial = calendarInitialValue(value, lower, max)
    setEarliest(lower); setDay(initial.slice(0, 10)); setMonth(initial.slice(0, 7)); setHour(initial.slice(11, 13)); setMinute(initial.slice(14, 16)); popup.setOpen(true)
  }
  const candidate = calendarValue(day, hour, minute)
  const valid = candidate !== null && (!earliest || candidate >= earliest) && (!max || candidate <= max)
  const today = vietnamNow().slice(0, 10)
  return <div ref={root} className={`vs-date ${popup.open ? 'vs-choice-open' : ''}`}>
    <button type="button" ref={trigger} className="vs-choice-trigger" aria-label={`${label}: ${calendarLabel(value)}`} aria-expanded={popup.open} aria-controls={popup.open ? popup.id : undefined} disabled={disabled} onClick={openPicker}>
      <span className="vs-choice-text"><span className="vs-control-label">{label}</span><strong>{calendarLabel(value)}</strong></span>
      <svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><rect x="3" y="5" width="18" height="16" rx="3"/><path d="M7 3v4m10-4v4M3 10h18m-13 4h2m4 0h2m-8 4h2"/></svg>
    </button>
    {popup.open && <div id={popup.id} role="group" aria-label={`Chọn thời gian ${label.toLowerCase()}`} className="vs-popover vs-calendar">
      <CalendarHeading month={month} lower={earliest} upper={max} onChange={setMonth}/>
      <div className="vs-calendar-grid">{weekdays.map(w => <span className="vs-weekday" key={w}>{w}</span>)}{calendarDays(month).map(date => <button key={date} type="button" disabled={date.slice(0, 7) !== month || date < earliest.slice(0, 10) || Boolean(max && date > max.slice(0, 10))} aria-label={date.split('-').reverse().join('/')} aria-pressed={date === day} className={`${date === day ? 'vs-day-selected' : ''} ${date === today ? 'vs-today' : ''}`} onClick={() => setDay(date)}>{Number(date.slice(-2))}</button>)}</div>
      <div className="vs-clock"><span>{mode === 'rental' ? 'Giờ nhận/trả (24 giờ)' : 'Giờ (24 giờ)'}</span><div><label>Giờ<input aria-label={`${label} - giờ`} inputMode="numeric" maxLength={2} onKeyDown={event => { if (event.key === 'Enter') event.preventDefault() }} value={hour} onChange={e => setHour(e.target.value.replace(/\D/g, '').slice(0, 2))}/></label><b>:</b><label>Phút<input aria-label={`${label} - phút`} inputMode="numeric" maxLength={2} onKeyDown={event => { if (event.key === 'Enter') event.preventDefault() }} value={minute} onChange={e => setMinute(e.target.value.replace(/\D/g, '').slice(0, 2))}/></label></div></div>
      {valid && minimumHint && min && <p className="vs-popup-hint">{minimumHint}.</p>}
      {!valid && <p className="vs-popup-hint" role="status">{candidate && min && candidate < min && minimumHint ? minimumHint : candidate && max && candidate > max ? mode === 'rental' ? 'Thời gian thuê tối đa 30 ngày.' : 'Vượt quá thời điểm cho phép.' : 'Chọn giờ 00–23, phút 00–59 và thời điểm hợp lệ.'}</p>}
      <div className="vs-calendar-actions"><button type="button" onClick={() => { onChange(''); popup.close() }}>Xóa</button><button type="button" className="vs-primary" disabled={!valid} onClick={() => { if (candidate && valid) { onChange(candidate); popup.close() } }}>Chọn thời gian</button></div>
    </div>}
  </div>
}


// Date-only expiry selection: no rental-time restrictions or timezone conversion.
export function SearchDateOnly({ label, value, onChange, min = '', max = '', allowPast = false, disabled = false }: {
  label: string; value: string; onChange: (value: string) => void; min?: string; max?: string; allowPast?: boolean; disabled?: boolean
}) {
  const root = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const popup = usePopup(root, trigger)
  const today = vietnamNow().slice(0, 10)
  const lower = allowPast ? min : min > today ? min : today
  const [month, setMonth] = useState('')
  const [day, setDay] = useState('')
  function openPicker() {
    if (popup.open) { popup.close(); return }
    const initial = calendarInitialValue(value ? `${value}T00:00` : '', lower ? `${lower}T00:00` : '', max ? `${max}T23:59` : '').slice(0, 10)
    setDay(initial); setMonth(initial.slice(0, 7)); popup.setOpen(true)
  }
  const valid = (!lower || day >= lower) && (!max || day <= max) && calendarValue(day, '00', '00') !== null
  return <div ref={root} className={`vs-date ${popup.open ? 'vs-choice-open' : ''}`}>
    <button type="button" ref={trigger} className="vs-choice-trigger" aria-label={`${label}: ${value || 'Chọn ngày'}`} aria-expanded={popup.open} aria-controls={popup.open ? popup.id : undefined} disabled={disabled} onClick={openPicker}>
      <span className="vs-choice-text"><span className="vs-control-label">{label}</span><strong>{value ? value.split('-').reverse().join('/') : 'Chọn ngày'}</strong></span>
      <svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><rect x="3" y="5" width="18" height="16" rx="3"/><path d="M7 3v4m10-4v4M3 10h18m-13 4h2m4 0h2m-8 4h2"/></svg>
    </button>
    {popup.open && <div id={popup.id} role="group" aria-label={label} className="vs-popover vs-calendar">
      <CalendarHeading month={month} lower={lower} upper={max} onChange={setMonth}/>
      <div className="vs-calendar-grid">{weekdays.map(w => <span className="vs-weekday" key={w}>{w}</span>)}{calendarDays(month).map(date => <button key={date} type="button" disabled={date.slice(0, 7) !== month || date < lower || Boolean(max && date > max)} aria-label={date.split('-').reverse().join('/')} aria-pressed={date === day} className={`${date === day ? 'vs-day-selected' : ''} ${date === today ? 'vs-today' : ''}`} onClick={() => setDay(date)}>{Number(date.slice(-2))}</button>)}</div>
      <div className="vs-calendar-actions"><button type="button" onClick={() => { onChange(''); popup.close() }}>Xóa</button><button type="button" className="vs-primary" disabled={!valid} onClick={() => { if (valid) { onChange(day); popup.close() } }}>Chọn ngày</button></div>
    </div>}
  </div>
}
