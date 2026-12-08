import { Link } from 'react-router-dom'

export function PendingFeaturePage({ title }: { title: string }) {
  return (
    <main className="mx-auto max-w-6xl px-5 py-12">
      <h1 className="text-3xl font-bold">{title}</h1>
      <p className="mt-4 text-slate-600">Chức năng đang được phát triển. Chưa có dữ liệu nghiệp vụ.</p>
      <Link className="mt-6 inline-block font-semibold text-blue-700" to="/">Về trang chủ</Link>
    </main>
  )
}
