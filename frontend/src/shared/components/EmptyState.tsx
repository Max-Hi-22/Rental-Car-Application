import { Inbox } from 'lucide-react'

export function EmptyState({ message = 'Chưa có dữ liệu.' }: { message?: string }) {
  return <div className="flex flex-col items-center gap-3 rounded-[10px] border border-[#d9e3e9] bg-white p-6 text-center text-sm text-slate-600">
    <Inbox aria-hidden="true" className="h-8 w-8 text-[#075f7d]" strokeWidth={1.5}/>
    <p>{message}</p>
  </div>
}
