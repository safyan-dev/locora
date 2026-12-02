import type { FieldError } from 'react-hook-form'
import type { ReactNode } from 'react'
import { Input, Label } from '@locora/ui'
import { cn } from '@locora/utils'

/** Renders a labelled input with its validation message in one consistent place. */
export function TextField({
  id,
  label,
  error,
  hint,
  type = 'text',
  placeholder,
  autoComplete,
  ...field
}: {
  id: string
  label: string
  error?: FieldError | undefined
  hint?: string | undefined
  type?: string | undefined
  placeholder?: string | undefined
  autoComplete?: string | undefined
} & Record<string, unknown>) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <Input
        id={id}
        type={type}
        placeholder={placeholder}
        autoComplete={autoComplete}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${id}-error` : undefined}
        {...field}
      />
      {hint && !error ? <p className="text-xs text-muted-foreground">{hint}</p> : null}
      {error ? (
        <p id={`${id}-error`} className="text-xs text-destructive" role="alert">
          {error.message}
        </p>
      ) : null}
    </div>
  )
}

/** Non-field form error: server-side problem that is not tied to one input. */
export function FormError({
  message,
  className,
}: {
  message?: string | undefined
  className?: string | undefined
}) {
  if (!message) {
    return null
  }

  return (
    <p className={cn('rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive', className)} role="alert">
      {message}
    </p>
  )
}

/** Applies ProblemDetails field errors to a form. Returns true when any were applied. */
export function applyServerErrors<TFieldName extends string>(
  details: Record<string, string[]> | undefined,
  setError: (name: TFieldName, error: { type: string; message: string }) => void,
): boolean {
  if (!details) {
    return false
  }

  let applied = false

  for (const [field, messages] of Object.entries(details)) {
    const message = messages[0]

    if (!message) {
      continue
    }

    // The API returns PascalCase field names; form fields are camelCase.
    const name = (field.charAt(0).toLowerCase() + field.slice(1)) as TFieldName
    setError(name, { type: 'server', message })
    applied = true
  }

  return applied
}

export function FieldRow({ children }: { children: ReactNode }) {
  return <div className="grid gap-3 sm:grid-cols-2">{children}</div>
}
