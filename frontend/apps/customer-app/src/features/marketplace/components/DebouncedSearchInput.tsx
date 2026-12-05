import { useEffect, useState } from 'react'
import { SearchInput } from '@locora/ui'

/**
 * A search field that owns its keystrokes and commits on a debounce, so typing never fires a
 * request per character. Follows the committed value when it changes underneath (browser back,
 * another control clearing it).
 */
export function DebouncedSearchInput({
  value,
  onCommit,
  placeholder,
  ariaLabel,
  className,
  autoFocus = false,
}: {
  value: string
  onCommit: (value: string) => void
  placeholder: string
  ariaLabel: string
  className?: string | undefined
  autoFocus?: boolean
}) {
  const [draft, setDraft] = useState(value)
  const [lastValue, setLastValue] = useState(value)

  if (value !== lastValue) {
    setLastValue(value)
    setDraft(value)
  }

  useEffect(() => {
    if (draft === value) {
      return
    }

    const timer = setTimeout(() => onCommit(draft), 300)
    return () => clearTimeout(timer)
  }, [draft, value, onCommit])

  return (
    <SearchInput
      value={draft}
      onValueChange={setDraft}
      placeholder={placeholder}
      aria-label={ariaLabel}
      autoFocus={autoFocus}
      className={className}
    />
  )
}
