export function EmptyState({ message = 'Chưa có dữ liệu.' }: { message?: string }) {
  return <p className="rounded-xl border border-slate-200 bg-white p-8 text-center text-slate-600">{message}</p>
}
