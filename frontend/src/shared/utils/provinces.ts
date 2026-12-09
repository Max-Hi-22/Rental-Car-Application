export const provinces = [
  { code: '79', name: 'TP. Hồ Chí Minh' },
  { code: '77', name: 'Bà Rịa - Vũng Tàu' },
] as const

export function getProvinceName(code: string): string {
  return provinces.find(p => p.code === code)?.name ?? code
}