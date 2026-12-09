import { Link, useNavigate } from 'react-router-dom'
import { useCallback, useState, type ReactNode } from 'react'
import { clearSession, signOut, updateAccount } from '../../../shared/api/sessionStore'
import type { AccountProfileDto } from '../../../shared/types/contracts'
import { accountApi, downloadDocument, markNotificationsRead, request } from '../api/accountApi'
import { ActionForm, button, ErrorNotice, field, getText, Input, Loaded, panel, Screen, secondary, useAction, Pager } from '../components/accountUi'
const accountStatusLabels: Record<string, string> = { ACTIVE: 'Đang hoạt động', LOCKED: 'Đã khóa', DEACTIVATED: 'Đã vô hiệu hóa' }
const verificationLabels: Record<string, string> = { UNVERIFIED: 'Chưa xác minh', PENDING: 'Chờ xét duyệt', VERIFIED: 'Đã xác minh', REJECTED: 'Bị từ chối', EXPIRED: 'Đã hết hạn' }
const roleLabels: Record<string, string> = { GUEST: 'Khách', RENTER: 'Khách thuê', VEHICLE_OWNER: 'Chủ xe', ADMIN: 'Quản trị viên' }

export function AccountPage() {
  return <main className="mx-auto max-w-6xl space-y-6 px-4 py-8 sm:px-6">
    <div><p className="text-sm font-medium text-blue-700">MRcar / Tài khoản</p><h1 className="mt-2 text-3xl font-bold tracking-tight">Tài khoản của tôi</h1><p className="mt-2 text-sm text-slate-600">Quản lý hồ sơ, giấy tờ và bảo mật tài khoản của bạn.</p></div>
    <Loaded load={accountApi.me}>{(data, reload) => <Profile data={data} reload={reload}/>}</Loaded>
  </main>
}

function Profile({data,reload}:{data:AccountProfileDto;reload:()=>void}) {
  const navigate = useNavigate()
  const action = useAction()
  const [selected, setSelected] = useState<'profile' | 'security' | 'sessions' | 'deactivate' | 'documents' | 'owner'>('profile')
  const initials = data.displayName.trim().split(/\s+/).slice(0, 2).map(word => word[0]).join('').toUpperCase() || 'U'
  const roles = data.effectiveRoles.map(role => roleLabels[role] ?? role).join(' · ')
  const verified = data.verificationStatus === 'VERIFIED'
  const owner = data.effectiveRoles.includes('VEHICLE_OWNER')
  const navClass = 'block rounded-lg px-3 py-2.5 text-sm font-medium text-slate-700 hover:bg-blue-50 hover:text-blue-700 focus-visible:outline-2 focus-visible:outline-blue-700'
  return <div className="grid items-start gap-6 lg:grid-cols-[260px_minmax(0,1fr)]">
    <aside className="space-y-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm lg:sticky lg:top-4">
      <div className="flex items-center gap-3 border-b border-slate-100 pb-4">
        <div aria-hidden="true" className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-blue-100 text-lg font-bold text-blue-800">{initials}</div>
        <div className="min-w-0"><p className="break-words font-semibold">{data.displayName}</p><p className="mt-1 text-xs text-slate-600">{roles || 'Khách'}</p></div>
      </div>
      <nav aria-label="Quản lý tài khoản" className="space-y-1">
        {([
          ['profile', 'Thông tin cá nhân'], ['documents', 'Hồ sơ CCCD/GPLX'],
          ['owner', owner ? 'Hồ sơ chủ xe' : 'Đăng ký chủ xe'],
          ['security', 'Bảo mật tài khoản'], ['sessions', 'Phiên đăng nhập'], ['deactivate', 'Vô hiệu hóa tài khoản'],
        ] as const).map(([id, label]) => <button key={id} type="button" aria-current={selected === id ? 'page' : undefined} className={`${navClass} w-full text-left ${selected === id ? 'bg-blue-50 text-blue-700' : ''}`} onClick={() => setSelected(id)}>{label}</button>)}
      </nav>
      <button type="button" className={`${secondary} w-full text-red-700`} disabled={action.busy} onClick={()=>void action.run(async()=>{await signOut(false);navigate('/login')})}>Đăng xuất</button>
      <ErrorNotice text={action.error}/>
    </aside>
    <div className="min-w-0 space-y-5">
      {selected === 'profile' && <section id="profile" className={`${panel} scroll-mt-4`}>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 pb-4"><div><h2 className="text-xl font-semibold">Thông tin cá nhân</h2><p className="mt-1 text-sm text-slate-600">Cập nhật thông tin liên hệ của bạn.</p></div><span className={`rounded-full px-3 py-1 text-xs font-medium ${verified ? 'bg-emerald-50 text-emerald-800' : 'bg-amber-50 text-amber-800'}`}>{verificationLabels[data.verificationStatus] ?? data.verificationStatus}</span></div>
        <div className="grid gap-3 rounded-lg bg-slate-50 p-4 text-sm sm:grid-cols-2">
          <div className="min-w-0"><p className="text-slate-500">Email</p><p className="mt-1 break-all font-medium">{data.email}</p><p className={`mt-1 text-xs ${data.emailVerified ? 'text-emerald-700' : 'text-amber-700'}`}>{data.emailVerified ? 'Email đã xác minh' : 'Chưa xác minh email'}</p></div>
          <div><p className="text-slate-500">Trạng thái tài khoản</p><p className="mt-1 font-medium">{accountStatusLabels[data.accountStatus] ?? data.accountStatus}</p><p className="mt-1 text-xs text-slate-600">{roles}</p></div>
        </div>
        {!data.emailVerified && <div className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">Bạn vẫn có thể đăng nhập và quản lý hồ sơ. <Link className="font-medium underline" to="/verify-email">Xác minh email</Link> để gửi giấy tờ và đủ điều kiện thuê xe.</div>}
        <ActionForm label="Lưu hồ sơ" onSubmit={async d=>{const profile=await request<AccountProfileDto>('/account/me','PATCH',{displayName:getText(d,'displayName'),phone:getText(d,'phone')||null,version:data.version});updateAccount(profile);reload()}}><div className="grid gap-4 sm:grid-cols-2"><Input label="Tên hiển thị" name="displayName" initial={data.displayName} maxLength={100}/><Input label="Điện thoại" name="phone" initial={data.phone??''} required={false} maxLength={32}/></div></ActionForm>
        <div className="border-t border-slate-100 pt-4"><button type="button" className={`${secondary} text-sm`} disabled={action.busy} onClick={()=>void action.run(async()=>{updateAccount(await accountApi.me());reload()})}>Cập nhật quyền hiện tại</button></div>
      </section>}
      {selected === 'security' && <section id="security" className="scroll-mt-4 space-y-4">
        <h2 className="text-xl font-semibold">Bảo mật tài khoản</h2>
        <div className={panel}><h3 className="font-semibold">Đổi mật khẩu</h3><p className="text-sm text-slate-600">Bạn sẽ cần đăng nhập lại sau khi đổi mật khẩu.</p><ActionForm autoComplete="off" label="Đổi mật khẩu" onSubmit={async d=>{await request('/account/change-password','POST',{currentPassword:getText(d,'current'),newPassword:getText(d,'next')});clearSession();navigate('/login')}}><Input label="Mật khẩu hiện tại" name="current" type="password" autoComplete="current-password" manualEntry maxLength={128}/><Input label="Mật khẩu mới" name="next" type="password" autoComplete="new-password" manualEntry maxLength={128}/></ActionForm></div>
        <div className={panel}><h3 className="font-semibold">Đổi email</h3><ActionForm autoComplete="off" label="Gửi mã vào email mới" onSubmit={async d=>{const email=getText(d,'newEmail').trim().toLowerCase();await request('/account/email-change','POST',{newEmail:email,currentPassword:getText(d,'emailChangePassword')});navigate('/account/email-change/confirm',{state:{email}})}}><Input label="Email mới" name="newEmail" type="email" autoComplete="off" manualEntry/><Input label="Mật khẩu hiện tại" name="emailChangePassword" type="password" autoComplete="off" manualEntry maxLength={128}/></ActionForm><Link to="/account/email-change/confirm" className="text-sm text-blue-700 underline">Xác nhận mã email mới</Link></div>
      </section>}
      {selected === 'sessions' && <section id="sessions" className={`${panel} scroll-mt-4`}><h2 className="text-xl font-semibold">Phiên đăng nhập</h2><p className="text-sm text-slate-600">Đăng xuất khỏi thiết bị hiện tại hoặc tất cả thiết bị.</p><div className="flex flex-wrap gap-2"><button className={secondary} disabled={action.busy} onClick={()=>void action.run(async()=>{await signOut(false);navigate('/login')})}>Đăng xuất</button><button className={secondary} disabled={action.busy} onClick={()=>void action.run(async()=>{await signOut(true);navigate('/login')})}>Đăng xuất mọi phiên</button></div><ErrorNotice text={action.error}/></section>}
      {selected === 'deactivate' && <section id="deactivate" className={`${panel} scroll-mt-4 border-red-200`}><h2 className="text-xl font-semibold text-red-800">Vô hiệu hóa tài khoản</h2><p className="text-sm text-slate-600">Không xóa lịch sử; hệ thống kiểm tra nghĩa vụ trước khi thực hiện.</p><ActionForm autoComplete="off" label="Vô hiệu hóa" onSubmit={async d=>{if(!window.confirm('Xác nhận vô hiệu hóa tài khoản?'))return;await request('/account/deactivate','POST',{reason:getText(d,'deactivationReason'),reauthProof:getText(d,'deactivationPassword')});clearSession();navigate('/login')}}><Input name="deactivationReason" label="Lý do" autoComplete="off" manualEntry maxLength={1000}/><Input name="deactivationPassword" type="password" autoComplete="off" manualEntry label="Xác thực mật khẩu" maxLength={128}/></ActionForm></section>}
      {selected === 'documents' && <IdentityDocumentsPage embedded/>}
      {selected === 'owner' && <OwnerApplicationsPage embedded/>}
    </div>
  </div>
}
function AccountSectionScreen({title, embedded, children}: {title:string; embedded:boolean; children:ReactNode}) { return embedded ? <div className="space-y-4"><h2 className="text-xl font-semibold">{title}</h2>{children}</div> : <Screen title={title}>{children}</Screen> }
export function IdentityDocumentsPage({embedded = false}: {embedded?: boolean} = {}){const action=useAction();return <AccountSectionScreen title="Xác minh danh tính" embedded={embedded}><section className={panel}><p>Chỉ sử dụng giấy tờ mô phỏng khi demo. JPG, PNG hoặc PDF tối đa 5 MiB. Admin duyệt thủ công.</p><Loaded load={accountApi.documents}>{(docs,reload)=><><ActionForm label="Gửi hồ sơ" onSubmit={async d=>{await request('/account/identity-documents','POST',d);updateAccount(await accountApi.me());reload()}}><label className="block">Loại giấy tờ<select name="documentType" className={field}><option value="NATIONAL_ID">CCCD</option><option value="DRIVER_LICENSE">Giấy phép lái xe</option><option value="SELFIE">Selfie (tùy chọn)</option></select></label><input required type="file" name="file" accept="image/jpeg,image/png,application/pdf" className={field}/></ActionForm><ErrorNotice text={action.error}/>{docs.length===0?<p>Chưa có hồ sơ.</p>:docs.map(d=><div className="rounded border p-3 space-y-2" key={d.documentId}><p className="font-semibold">{({ NATIONAL_ID: 'CCCD', DRIVER_LICENSE: 'Giấy phép lái xe', SELFIE: 'Ảnh chân dung' } as Record<string, string>)[d.documentType] ?? d.documentType} · {({ APPROVED: 'Đã duyệt', PENDING: 'Chờ duyệt', REJECTED: 'Bị từ chối', EXPIRED: 'Hết hạn' } as Record<string, string>)[d.documentStatus] ?? d.documentStatus} · v{d.documentVersion}</p><p>Hạn: {d.expiresOn??'—'} · {d.rejectionReason??''}</p><button className={secondary} disabled={action.busy} onClick={()=>void action.run(()=>downloadDocument(d.documentId))}>Tải hồ sơ</button> <button className={secondary} disabled={action.busy} onClick={()=>{if(window.confirm('Xóa hồ sơ hiện hành có thể làm mất quyền thuê/cho thuê. Tiếp tục?'))void action.run(async()=>{await request(`/account/identity-documents/${d.documentId}`,'DELETE');updateAccount(await accountApi.me());reload()})}}>Xóa</button></div>)}</>}</Loaded></section></AccountSectionScreen>}
export function OwnerApplicationsPage({embedded = false}: {embedded?: boolean} = {}){return <AccountSectionScreen title="Đăng ký trở thành chủ xe" embedded={embedded}><section className={panel}><Loaded load={accountApi.application}>{(app,reload)=><><p>{app?`Trạng thái: ${app.status}`:'Chưa gửi yêu cầu.'}</p>{app?.reviewReason&&<p>{app.reviewReason}</p>}{(!app||['REJECTED','REVOKED'].includes(app.status))&&<ActionForm label="Gửi yêu cầu" onSubmit={async d=>{await request('/account/owner-applications','POST',{reason:getText(d,'reason')||null});updateAccount(await accountApi.me());reload()}}><Input label="Lý do (tùy chọn)" name="reason" required={false} maxLength={1000}/></ActionForm>}<p>Chỉ tài khoản có hồ sơ Renter hợp lệ mới được duyệt quyền VEHICLE_OWNER.</p></>}</Loaded></section></AccountSectionScreen>}
export function NotificationsPage({embedded = false}: {embedded?: boolean} = {}){const[page,setPage]=useState(1);const load=useCallback(()=>accountApi.notifications(page),[page]);const action=useAction();return <AccountSectionScreen title="Thông báo" embedded={embedded}><Loaded key={page} load={load}>{(data,reload)=><section className={panel}><ErrorNotice text={action.error}/><button className={button} disabled={action.busy} onClick={()=>void action.run(async()=>{await markNotificationsRead();reload()})}>Đánh dấu đã đọc tất cả</button>{!data.items.length&&<p>Không có thông báo.</p>}{data.items.map(n=><div key={n.notificationId} className="rounded border p-3"><h2 className="font-semibold">{n.title}</h2><p>{n.message}</p><p className="text-sm text-slate-600">{new Date(n.createdAt).toLocaleString('vi-VN')} · {n.readAt?'Đã đọc':'Chưa đọc'}</p>{!n.readAt&&<button className={secondary} disabled={action.busy} onClick={()=>void action.run(async()=>{await markNotificationsRead(n.notificationId);reload()})}>Đã đọc</button>}</div>)}<Pager page={page} total={data.totalPages} onChange={setPage}/></section>}</Loaded></AccountSectionScreen>}
