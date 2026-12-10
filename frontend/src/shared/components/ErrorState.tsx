import { CircleAlert } from 'lucide-react'

export function ErrorState({ message }: { message: string }) {
  return <div role="alert" className="flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800">
    <CircleAlert aria-hidden="true" className="mt-0.5 h-4 w-4 shrink-0"/>
    <p className="min-w-0 break-words">{message}</p>
  </div>
}
