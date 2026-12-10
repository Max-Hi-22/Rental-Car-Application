export function LoadingState({ message = 'Đang tải dữ liệu...' }: { message?: string }) {
  return <div role="status" className="space-y-3 rounded-[10px] border border-[#d9e3e9] bg-white p-4">
    <span className="sr-only">{message}</span>
    <div aria-hidden="true" className="space-y-3 motion-safe:animate-pulse">
      <div className="h-4 w-1/3 rounded bg-slate-200"/>
      <div className="h-3 w-full rounded bg-slate-100"/>
      <div className="h-3 w-2/3 rounded bg-slate-100"/>
    </div>
  </div>
}
