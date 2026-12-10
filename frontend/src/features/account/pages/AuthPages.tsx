import { useState, type ReactNode } from 'react'
import { CarFront, KeyRound, Gauge, Fuel, MapPin, Navigation, Compass, CircleParking, ShieldCheck, Route, Wrench, CalendarDays } from 'lucide-react'
import logo from '../../../assets/mrcar-logo-white.svg'
import './authPages.css'
import { ApiClientError } from '../../../shared/api/apiClient'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { signIn, clearSession, updateAccount } from '../../../shared/api/sessionStore'
import { useAuth } from '../components/useAuth'
import { request, accountApi } from '../api/accountApi'
import { ActionForm, button, ErrorNotice, field, getText, Input, panel, secondary, useAction } from '../components/accountUi'

const authIcons = [CarFront, KeyRound, Gauge, Fuel, MapPin, Navigation, Compass, CircleParking, ShieldCheck, Route, Wrench, CalendarDays]

function AuthScreen({ title, children }: { title: string; children: ReactNode }) {
  return (
    <main className="mr-auth-page">
      <div className="mr-auth-icons" aria-hidden="true">
        {Array.from({ length: 24 }, (_, index) => {
          const Icon = authIcons[index % authIcons.length]
          return <span key={index} className="mr-auth-icon" style={{
            left: `${(index * 37 + 3) % 96}%`,
            width: `${24 + (index * 13) % 29}px`,
            animationDuration: `${16 + (index * 7) % 13}s`,
            animationDelay: `-${(index * 11) % 28}s`,
            animationDirection: index % 3 === 0 ? 'reverse' : 'normal',
          }}><Icon strokeWidth={1.4} /></span>
        })}
      </div>
      <div className="mr-auth-shell">
        <Link to="/" className="mr-auth-brand" aria-label="MRcar - Trang chủ">
          <img src={logo} alt="" />
          <span>MR<span>car</span></span>
        </Link>
        <h1>{title}</h1>
        {children}
      </div>
    </main>
  )
}

export function LoginPage() {
  const navigate=useNavigate()
  return <AuthScreen title="Đăng nhập"><section className={`${panel} mx-auto max-w-md`}><ActionForm label="Đăng nhập" onSubmit={async d=>{await signIn(getText(d,'email'),getText(d,'password'));navigate('/account',{replace:true})}}><Input label="Email" name="email" type="email" autoComplete="username" maxLength={254}/><Input label="Mật khẩu" name="password" type="password" autoComplete="current-password" maxLength={128}/></ActionForm><div className="flex flex-wrap gap-3 text-sm text-blue-700"><Link to="/forgot-password">Quên mật khẩu</Link><Link to="/verify-email">Xác minh email</Link><Link to="/register">Đăng ký</Link></div></section></AuthScreen>
}
export function RegisterPage() {
  const navigate = useNavigate()
  return <AuthScreen title="Tạo tài khoản"><section className={`${panel} mx-auto max-w-md`}>
    <ActionForm label="Đăng ký" onSubmit={async d=>{
      const email = getText(d,'email').trim().toLowerCase()
      const password = getText(d,'password')
      let deliveryFailed = false
      try {
        await request('/auth/register','POST',{email,password,displayName:getText(d,'displayName'),phone:getText(d,'phone')||null})
      } catch(error) {
        if (!(error instanceof ApiClientError) || !error.errors.some(e=>e.code==='ACCOUNT_CREATED_EMAIL_DELIVERY_FAILED')) throw error
        deliveryFailed = true
      }
      // Account is already created; a login failure must not prompt registration again.
      let loginFailed = false
      try { await signIn(email,password) } catch { loginFailed = true }
      navigate('/verify-email',{replace:true,state:{email,deliveryFailed,loginFailed}})
    }}>
      <Input label="Họ tên hiển thị" name="displayName" maxLength={100}/>
      <Input label="Email" name="email" type="email" autoComplete="email" maxLength={254}/>
      <Input label="Điện thoại" name="phone" required={false} maxLength={32}/>
      <Input label="Mật khẩu (8–128 ký tự, có chữ và số)" name="password" type="password" autoComplete="new-password" maxLength={128}/>
    </ActionForm><Link className="text-blue-700 underline" to="/login">Đã có tài khoản?</Link>
  </section></AuthScreen>
}
export function VerifyEmailPage(){
  const {session}=useAuth()
  const navigate=useNavigate()
  const location=useLocation()
  const context=location.state as {email?:string;deliveryFailed?:boolean;loginFailed?:boolean}|null
  const knownEmail=context?.email || session?.account.email || ''
  const [email,setEmail]=useState(knownEmail)
  const resend=useAction()
  const [nextResend,setNextResend]=useState(0)
  const matchingSession=!!session && session.account.email.toLowerCase()===email.trim().toLowerCase()
  return <AuthScreen title="Xác minh email"><section className={`${panel} mx-auto max-w-md`}>
    <p>Nhập mã OTP gồm 6 chữ số. Mã có hiệu lực 5 phút.</p>
    {knownEmail ? <p className="break-all text-sm text-slate-600">Email: <strong>{email}</strong></p> : <label className="block text-sm font-medium">Email<input className={field} type="email" value={email} onChange={e=>setEmail(e.target.value)} autoComplete="email" maxLength={254}/></label>}
    {context?.deliveryFailed && <p role="alert" className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">Tài khoản đã tạo nhưng chưa gửi được mã. Hãy thử gửi lại hoặc xác minh sau.</p>}
    {context?.loginFailed && <p className="text-sm text-slate-600">Tài khoản đã tạo. Bạn có thể đăng nhập lại sau khi xác minh.</p>}
    <ActionForm label="Xác minh" onSubmit={async d=>{
      await request('/auth/verify-email','POST',{email:email.trim(),code:getText(d,'code').trim()})
      if(matchingSession) { updateAccount(await accountApi.me());navigate('/account',{replace:true}) }
      else navigate('/login',{replace:true})
    }}>
      <label className="block text-sm font-medium">Mã xác nhận<input className={`${field} text-center text-xl tracking-widest`} name="code" type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" minLength={6} maxLength={6} required/></label>
    </ActionForm>
    <ErrorNotice text={resend.error}/>{resend.message&&<p role="status" className="text-sm text-green-800">{resend.message}</p>}
    <button type="button" className={`${secondary} w-full`} disabled={resend.busy||!email.trim()} onClick={()=>void resend.run(async()=>{
      if(Date.now()<nextResend)throw new Error('Vui lòng đợi 60 giây trước khi gửi lại.')
      await request('/auth/resend-verification','POST',{email:email.trim()})
      setNextResend(Date.now()+60000)
    },'Nếu tài khoản phù hợp, mã mới sẽ được gửi. Kiểm tra hộp thư và thư rác.')}>Gửi lại mã</button>
    <button type="button" className={`${button} w-full`} onClick={()=>navigate(matchingSession?'/account':'/login',{replace:true})}>Xác minh sau</button>
  </section></AuthScreen>
}
export function ForgotPasswordPage(){return <AuthScreen title="Khôi phục mật khẩu"><section className={`${panel} mx-auto max-w-md`}><ActionForm label="Gửi hướng dẫn" success="Nếu tài khoản đã xác minh email, kiểm tra hộp thư và thư rác để lấy mã khôi phục." onSubmit={d=>request('/auth/forgot-password','POST',{email:getText(d,'email')})}><Input name="email" label="Email" type="email"/></ActionForm><Link className="underline" to="/reset-password">Đã có mã khôi phục</Link></section></AuthScreen>}
export function ResetPasswordPage(){const navigate=useNavigate();return <AuthScreen title="Đặt lại mật khẩu"><section className={`${panel} mx-auto max-w-md`}><ActionForm label="Đặt lại" onSubmit={async d=>{await request('/auth/reset-password','POST',{token:getText(d,'token'),newPassword:getText(d,'password')});clearSession();navigate('/login')}}><p>Mã khôi phục dùng một lần, có hiệu lực 30 phút. Sao chép đầy đủ mã trong email.</p><Input label="Mã khôi phục" name="token" maxLength={64}/><Input label="Mật khẩu mới" type="password" name="password" autoComplete="new-password" maxLength={128}/></ActionForm></section></AuthScreen>}
export function EmailChangeConfirmPage(){
  const navigate=useNavigate()
  const {session}=useAuth()
  const location=useLocation()
  const context=location.state as {email?:string}|null
  if(!session)return <AuthScreen title="Xác minh địa chỉ email mới"><section className={panel}><p>Đăng nhập bằng email hiện tại để xác nhận thay đổi.</p><Link to="/login" className="text-blue-700 underline">Đăng nhập</Link></section></AuthScreen>
  return <AuthScreen title="Xác minh địa chỉ email mới"><section className={`${panel} mx-auto max-w-md`}>
    {context?.email&&<p className="break-all">Email mới: <strong>{context.email}</strong></p>}
    <p className="text-sm text-slate-600">Email hiện tại chỉ thay đổi sau khi xác minh thành công. Mã có hiệu lực 5 phút.</p>
    <ActionForm label="Xác nhận email" onSubmit={async d=>{await request('/account/email-change/confirm','POST',{code:getText(d,'code').trim()});clearSession();navigate('/login',{replace:true})}}>
      <label className="block text-sm font-medium">Mã xác nhận<input className={field} name="code" type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" minLength={6} maxLength={6} required/></label>
    </ActionForm><Link to="/account" className="text-blue-700 underline">Về tài khoản để gửi lại mã</Link>
  </section></AuthScreen>
}