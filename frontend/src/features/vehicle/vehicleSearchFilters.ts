export const DAY_PRICE = { floor: 10000, ceiling: 3000000, step: 10000 }
export const HOUR_PRICE = { floor: 10000, ceiling: 1000000, step: 10000 }

type PriceLimits = { floor: number; ceiling: number; step: number }

// Extra positions outside the finite bounds mean no lower/upper constraint.
export function rangeEndpoints(limits: PriceLimits) {
  return { lower: limits.floor - limits.step, upper: limits.ceiling + limits.step }
}

export function selectedPriceBounds(low: string, high: string, limits: PriceLimits) {
  const min = low === '' ? undefined : Number(low)
  const max = high === '' ? undefined : Number(high)
  for (const value of [min, max]) {
    if (value !== undefined && (!Number.isSafeInteger(value) || value < limits.floor || value > limits.ceiling || (value - limits.floor) % limits.step !== 0))
      throw new Error('Khoảng giá không hợp lệ.')
  }
  if (min !== undefined && max !== undefined && min > max) throw new Error('Khoảng giá không hợp lệ.')
  return { min, max }
}
