import { apiRequest } from '../../../shared/api/apiClient'
import { accessToken } from '../../../shared/api/sessionStore'
import type { PagedDto } from '../../../shared/types/api'
import type { AccountProfileDto, AccountSummaryDto, IdentityDocumentDto } from '../../../shared/types/contracts'
import type { OwnerApplicationStatus } from '../../../shared/types/enums'
export interface OwnerApplication { applicationId: string; accountId: string; status: OwnerApplicationStatus; reason: string | null; reviewReason: string | null; createdAt: string; version: string }
export interface AdminIdentity { accountId: string; accountVersion: string; document: IdentityDocumentDto }
export interface NotificationItem { notificationId: string; title: string; message: string; notificationType: string; entityType: string | null; entityId: string | null; readAt: string | null; createdAt: string }
export async function request<T>(path: string, method = 'GET', data?: unknown): Promise<T> {
  return (await apiRequest<T>(path, { method, body: data instanceof FormData ? data : data === undefined ? undefined : JSON.stringify(data) })).data as T
}
export const accountApi = {
  me: () => request<AccountProfileDto>('/account/me'),
  documents: () => request<IdentityDocumentDto[]>('/account/identity-documents'),
  application: () => request<OwnerApplication | null>('/account/owner-applications/current'),
  adminAccounts: (q: string, page: number, status: string, role: string, verificationStatus: string) => request<PagedDto<AccountSummaryDto>>(`/admin/accounts?${new URLSearchParams({ q, page: String(page), status, role, verificationStatus })}`),
  adminDocuments: (page: number) => request<PagedDto<AdminIdentity>>(`/admin/identity-documents?documentStatus=PENDING&page=${page}`),
  adminApplications: (page: number) => request<PagedDto<OwnerApplication>>(`/admin/owner-applications?status=PENDING&page=${page}`),
  unreadNotificationCount: async () => (await request<PagedDto<NotificationItem>>('/notifications?unreadOnly=true&page=1&pageSize=1')).totalItems,
  notifications: (page: number, unreadOnly = false) => request<PagedDto<NotificationItem>>(`/notifications?page=${page}&unreadOnly=${unreadOnly}`),
}
export async function downloadDocument(id: string) {
  const token = await accessToken()
  if (!token) throw new Error('Vui lòng đăng nhập lại.')
  const response = await fetch(`/api/v1/account/identity-documents/${encodeURIComponent(id)}/file`, { headers: { Authorization: `Bearer ${token}` }, credentials: 'same-origin' })
  if (!response.ok) throw new Error('Không thể tải hồ sơ được cấp quyền.')
  const blob = await response.blob()
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url; link.download = `identity-document.${blob.type === 'application/pdf' ? 'pdf' : blob.type === 'image/png' ? 'png' : 'jpg'}`
  document.body.appendChild(link); link.click(); link.remove(); window.setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export async function markNotificationsRead(notificationId?: string) {
  await request(notificationId ? `/notifications/${notificationId}/read` : '/notifications/read-all', 'POST')
  window.dispatchEvent(new Event('mrcar:notifications-changed'))
}
