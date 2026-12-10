// Small fixed-size QR encoder: version 3, byte mode, error correction L, mask 0.
// Only used for short local simulation identifiers; no bank account or payment URL.
export function demoQr(sessionId: string): boolean[][] {
  const id = sessionId.replaceAll('-', '').toLowerCase()
  if (!/^[0-9a-f]{32}$/.test(id)) throw new Error('Mã phiên không hợp lệ.')
  const bytes = new TextEncoder().encode(`MRCAR-DEMO:${id}`)
  const bits: number[] = []
  function push(value: number, count: number) {
    for (let i = count - 1; i >= 0; i--) bits.push((value >> i) & 1)
  }
  push(4, 4); push(bytes.length, 8)
  for (const byte of bytes) push(byte, 8)
  push(0, 4)
  while (bits.length % 8) bits.push(0)
  const data: number[] = []
  for (let i = 0; i < bits.length; i += 8) data.push(bits.slice(i, i + 8).reduce((a, b) => a * 2 + b, 0))
  for (let i = 0; data.length < 55; i++) data.push(i % 2 ? 0x11 : 0xec)

  // Reed–Solomon, one block of 55 data + 15 parity codewords.
  function multiply(a: number, b: number): number {
    let value = 0
    while (b) {
      if (b & 1) value ^= a
      a = (a << 1) ^ ((a & 128) ? 0x11d : 0)
      b >>= 1
    }
    return value
  }
  let generator = [1]
  let root = 1
  for (let i = 0; i < 15; i++) {
    const next = Array<number>(generator.length + 1).fill(0)
    generator.forEach((g, j) => { next[j] ^= g; next[j + 1] ^= multiply(g, root) })
    generator = next
    root = multiply(root, 2)
  }
  const remainder = [...data, ...Array<number>(15).fill(0)]
  for (let i = 0; i < data.length; i++) {
    const coefficient = remainder[i]
    generator.forEach((g, j) => { remainder[i + j] ^= multiply(g, coefficient) })
  }
  const codewords = [...data, ...remainder.slice(55)]
  const size = 29
  const cells = Array.from({ length: size }, () => Array<boolean | null>(size).fill(null))
  function set(x: number, y: number, dark: boolean) {
    if (x >= 0 && x < size && y >= 0 && y < size) cells[y][x] = dark
  }
  for (const [cx, cy] of [[3, 3], [size - 4, 3], [3, size - 4]]) {
    for (let dy = -4; dy <= 4; dy++) for (let dx = -4; dx <= 4; dx++) {
      const distance = Math.max(Math.abs(dx), Math.abs(dy))
      set(cx + dx, cy + dy, distance !== 2 && distance !== 4)
    }
  }
  for (let i = 8; i < size - 8; i++) {
    set(i, 6, i % 2 === 0); set(6, i, i % 2 === 0)
  }
  for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) {
    set(22 + dx, 22 + dy, Math.max(Math.abs(dx), Math.abs(dy)) !== 1)
  }
  const format = 0x77c4 // BCH-coded and masked format bits for level L, mask 0.
  const bit = (i: number) => ((format >> i) & 1) !== 0
  for (let i = 0; i <= 5; i++) set(8, i, bit(i))
  set(8, 7, bit(6)); set(8, 8, bit(7)); set(7, 8, bit(8))
  for (let i = 9; i < 15; i++) set(14 - i, 8, bit(i))
  for (let i = 0; i < 8; i++) set(size - 1 - i, 8, bit(i))
  for (let i = 8; i < 15; i++) set(8, size - 15 + i, bit(i))
  set(8, size - 8, true)
  let index = 0
  let up = true
  for (let right = size - 1; right > 0; right -= 2) {
    if (right === 6) right--
    for (let vert = 0; vert < size; vert++) {
      const y = up ? size - 1 - vert : vert
      for (let x = right; x >= right - 1; x--) {
        if (cells[y][x] !== null) continue
        const raw = index < codewords.length * 8 && ((codewords[index >> 3] >> (7 - index % 8)) & 1) !== 0
        cells[y][x] = raw !== ((x + y) % 2 === 0)
        index++
      }
    }
    up = !up
  }
  return cells.map(row => row.map(Boolean))
}
