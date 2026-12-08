import { Link } from 'react-router-dom'

export function HomePage() {
  return (
    <main>
      <section className="bg-slate-900 text-white">
        <div className="mx-auto max-w-6xl px-5 py-20 sm:py-28">
          <p className="mb-4 text-sm font-semibold tracking-widest text-blue-200 uppercase">Thuê xe tự lái</p>
          <h1 className="max-w-3xl text-4xl leading-tight font-bold sm:text-6xl">Chủ động hành trình.<br />Chọn xe theo nhu cầu.</h1>
          <p className="mt-5 max-w-xl text-lg text-slate-300">Tìm phương tiện, chọn thời gian thuê và gửi yêu cầu đến chủ xe ngay trên CarRental.</p>
          <Link to="/vehicles" className="mt-8 inline-block rounded-lg bg-blue-600 px-6 py-3 font-semibold hover:bg-blue-500">Khám phá xe</Link>
        </div>
      </section>
      <section className="mx-auto max-w-6xl px-5 py-12">
        <h2 className="text-2xl font-bold">Thuê xe như thế nào?</h2>
        <div className="mt-6 grid gap-4 md:grid-cols-3">
          {[
            ['01', 'Chọn xe', 'Tìm xe phù hợp với địa điểm và lịch thuê.'],
            ['02', 'Gửi yêu cầu', 'Xác minh tài khoản, nhận báo giá và chờ chủ xe chấp nhận.'],
            ['03', 'Bắt đầu chuyến đi', 'Thanh toán trước 40%, chuẩn bị tài sản bảo đảm và nhận xe theo lịch.'],
          ].map(([number, title, description]) => (
            <article key={number} className="rounded-xl border border-slate-200 bg-white p-6">
              <span className="text-sm font-semibold text-blue-700">{number}</span>
              <h3 className="mt-3 font-bold">{title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-slate-600">{description}</p>
            </article>
          ))}
        </div>
      </section>
    </main>
  )
}
