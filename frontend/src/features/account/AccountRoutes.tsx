import { Route } from 'react-router-dom'
import { Guard } from './components/accountUi'
import { EmailChangeConfirmPage, ForgotPasswordPage, LoginPage, RegisterPage, ResetPasswordPage, VerifyEmailPage } from './pages/AuthPages'
import { AccountPage, IdentityDocumentsPage, NotificationsPage, OwnerApplicationsPage } from './pages/AccountPages'
import { AdminAccountsPage, AdminIdentityPage, AdminOwnerApplicationsPage } from './pages/AdminAccountPages'
export const accountRoutes = <>
  <Route path="login" element={<LoginPage/>}/><Route path="register" element={<RegisterPage/>}/><Route path="verify-email" element={<VerifyEmailPage/>}/><Route path="forgot-password" element={<ForgotPasswordPage/>}/><Route path="reset-password" element={<ResetPasswordPage/>}/><Route path="account/email-change/confirm" element={<EmailChangeConfirmPage/>}/>
  <Route path="account" element={<Guard><AccountPage/></Guard>}/><Route path="account/identity-documents" element={<Guard nonAdmin><IdentityDocumentsPage/></Guard>}/><Route path="account/owner-applications" element={<Guard nonAdmin><OwnerApplicationsPage/></Guard>}/><Route path="notifications" element={<Guard><NotificationsPage/></Guard>}/>
  <Route path="admin/accounts" element={<Guard admin><AdminAccountsPage/></Guard>}/><Route path="admin/identity-documents" element={<Guard admin><AdminIdentityPage/></Guard>}/><Route path="admin/owner-applications" element={<Guard admin><AdminOwnerApplicationsPage/></Guard>}/>
</>
