import { Search, X } from 'lucide-react'
import { cn } from '@locora/utils'
import { Input } from './input'

interface SearchInputProps {
  value: string
  onValueChange: (value: string) => void
  placeholder?: string | undefined
  className?: string | undefined
  autoFocus?: boolean | undefined
}

export function SearchInput({
  value,
  onValueChange,
  placeholder = 'Search…',
  className,
  autoFocus = false,
}: SearchInputProps) {
  return (
    <div className={cn('relative w-full sm:max-w-xs', className)}>
      <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
      <Input
        value={value}
        onChange={(event) => onValueChange(event.target.value)}
        placeholder={placeholder}
        className="pl-9 pr-9"
        aria-label={placeholder}
        autoFocus={autoFocus}
      />
      {value ? (
        <button
          type="button"
          onClick={() => onValueChange('')}
          className="absolute right-2 top-1/2 -translate-y-1/2 rounded-sm p-1 text-muted-foreground hover:text-foreground"
          aria-label="Clear search"
        >
          <X className="size-3.5" />
        </button>
      ) : null}
    </div>
  )
}
