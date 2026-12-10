import { errorCodeMessage } from '../../../shared/api/errorMessages'

export function promotionMessage(code: string): string {
  return errorCodeMessage(code) ?? 'Ưu đãi hiện không khả dụng. Vui lòng kiểm tra lại điều kiện.'
}
