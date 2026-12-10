import { ShieldAlert, SearchX } from 'lucide-react'
import { Link } from 'react-router-dom'

export function AccessStatePage({ forbidden = false }: { forbidden?: boolean }) {
  const Icon = forbidden ? ShieldAlert : SearchX
  return <main className="mx-auto flex min-h-[50vh] max-w-xl flex-col items-center justify-center gap-4 px-5 py-10 text-center text-[#132f40]">
    <div className="rounded-[10px] bg-[#e4f6fb] p-4 text-[#075f7d]"><Icon aria-hidden="true" size={36} strokeWidth={1.5}/></div>
    <h1 className="text-2xl font-bold">{forbidden ? 'Không có quyền truy cập.' : 'Không tìm thấy trang'}</h1>
    <p className="text-sm text-slate-600">{forbidden ? 'Tài khoản của bạn không có quyền sử dụng chức năng này.' : 'Trang này không tồn tại hoặc đã được di chuyển.'}</p>
    <Link to="/" className="rounded-lg bg-[#075f7d] px-4 py-2.5 text-sm font-semibold text-white hover:bg-[#064b64]">Về trang chủ</Link>
  </main>
}
