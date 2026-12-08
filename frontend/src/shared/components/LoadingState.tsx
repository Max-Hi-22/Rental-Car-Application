export function LoadingState({ message = 'Đang tải dữ liệu...' }: { message?: string }) {
  return <p role="status" className="py-8 text-center text-slate-600">{message}</p>
}
