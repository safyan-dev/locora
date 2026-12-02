/**
 * The services bind request bodies from PascalCase JSON but serialise responses as
 * camelCase. Verified against the running stack:
 *   {"productId":…,"quantity":1} -> 400
 *   {"ProductId":…,"Quantity":1} -> 200
 * Transforming here keeps every feature module free of that detail.
 */
export function toPascalCaseKeys(value: unknown): unknown {
  if (Array.isArray(value)) {
    return value.map(toPascalCaseKeys)
  }

  if (value !== null && typeof value === 'object' && !(value instanceof Date)) {
    const result: Record<string, unknown> = {}

    for (const [key, entry] of Object.entries(value as Record<string, unknown>)) {
      const pascalKey = key.length > 0 ? key.charAt(0).toUpperCase() + key.slice(1) : key
      result[pascalKey] = toPascalCaseKeys(entry)
    }

    return result
  }

  return value
}
