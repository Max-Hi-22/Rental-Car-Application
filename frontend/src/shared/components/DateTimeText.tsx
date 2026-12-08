import { formatDateTime } from '../utils/format'

export function DateTimeText({ value }: { value: string }) {
  return <time dateTime={value}>{formatDateTime(value)}</time>
}
