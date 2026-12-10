export const provinces = [
  { code: '79', name: 'TP. Hồ Chí Minh' },
  { code: '77', name: 'Bà Rịa - Vũng Tàu' },
  { code: '01', name: 'Hà Nội' },
  { code: '48', name: 'Đà Nẵng' },
  { code: '75', name: 'Đồng Nai' },
  { code: '56', name: 'Khánh Hòa' },
  { code: '68', name: 'Lâm Đồng' },
  { code: '92', name: 'Cần Thơ' },
  { code: '72', name: 'Tây Ninh' },
  { code: '31', name: 'Hải Phòng' },
  { code: '22', name: 'Quảng Ninh' },
] as const

export function getProvinceName(code: string): string {
  return provinces.find(p => p.code === code)?.name ?? code
}