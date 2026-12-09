import { useId, useRef } from 'react'

export function CancellationPolicyNotice({ version }: { version: string }) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  return <>
    <button type="button" className="text-sm font-semibold text-blue-700 underline underline-offset-2" onClick={() => ref.current?.showModal()}>Xem chính sách hủy chuyến</button>
    <dialog ref={ref} aria-labelledby={titleId} className="m-auto max-h-[85vh] w-11/12 max-w-lg overflow-y-auto rounded-2xl border border-slate-200 bg-white p-6 text-slate-900 shadow-xl backdrop:bg-slate-950/50 backdrop:backdrop-blur-sm">
      <h2 id={titleId} className="text-xl font-bold">Chính sách hủy chuyến</h2>
      {version === 'CANCEL_V1' ? <div className="mt-4 space-y-3 text-sm leading-relaxed">
        <p>Phí hủy được tính trên khoản ứng trước hợp lệ đã được áp dụng vào chuyến thuê, không phải trên toàn bộ giá thuê.</p>
        <ul className="list-disc space-y-2 pl-5"><li>Khách hủy trước giờ nhận xe ít nhất 24 giờ: không mất phí.</li><li>Khách hủy trước giờ nhận xe dưới 24 giờ: phí 50% khoản ứng trước hợp lệ.</li><li>Chủ xe hủy hoặc chuyến không thể thực hiện do lỗi chủ xe/phương tiện: không mất phí.</li><li>Khách không đến nhận xe, được quản trị viên xác minh: phí 100% khoản ứng trước hợp lệ.</li></ul>
        <p>Chỉ được hủy thông thường trước giờ nhận xe; sau thời điểm đó cần báo cáo sự cố để được xử lý. Số tiền hoàn cuối cùng phụ thuộc kết quả đối soát thanh toán.</p>
      </div> : <p className="mt-4 text-sm">Chưa có nội dung hiển thị cho phiên bản chính sách này. Vui lòng liên hệ hỗ trợ trước khi xác nhận.</p>}
      <div className="mt-5 flex justify-end"><button type="button" className="rounded-lg bg-blue-700 px-4 py-2 text-white" onClick={() => ref.current?.close()}>Đóng</button></div>
    </dialog>
  </>
}
