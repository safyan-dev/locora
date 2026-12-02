import { ChevronLeft, ChevronRight } from 'lucide-react'
import { cn } from '@locora/utils'
import { Button } from './button'

interface PaginationProps {
  page: number
  totalPages: number
  totalCount?: number | undefined
  onPageChange: (page: number) => void
  className?: string | undefined
}

export function Pagination({ page, totalPages, totalCount, onPageChange, className }: PaginationProps) {
  const canGoBack = page > 1
  const canGoForward = page < totalPages

  return (
    <div
      className={cn(
        'flex flex-col gap-2 border-t border-border px-4 py-3 text-sm text-muted-foreground sm:flex-row sm:items-center sm:justify-between',
        className,
      )}
    >
      <span>
        {typeof totalCount === 'number' ? `${totalCount} result${totalCount === 1 ? '' : 's'}` : null}
        {totalPages > 0 ? ` · page ${page} of ${totalPages}` : null}
      </span>

      <div className="flex items-center gap-2">
        <Button
          size="sm"
          variant="outline"
          disabled={!canGoBack}
          onClick={() => onPageChange(page - 1)}
        >
          <ChevronLeft className="size-4" />
          Previous
        </Button>
        <Button
          size="sm"
          variant="outline"
          disabled={!canGoForward}
          onClick={() => onPageChange(page + 1)}
        >
          Next
          <ChevronRight className="size-4" />
        </Button>
      </div>
    </div>
  )
}
