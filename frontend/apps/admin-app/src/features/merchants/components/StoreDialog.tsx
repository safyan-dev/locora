import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, FieldRow, FormError, TextField } from '@locora/forms'
import { Button, FormDialog } from '@locora/ui'
import type { Store } from '@locora/types'
import { storeSchema, type StoreValues } from '../schemas'

export interface StoreDialogValues {
  name: string
  address: string
  openingTime: string | null
  closingTime: string | null
}

interface StoreDialogProps {
  store?: Store
  onSubmit: (values: StoreDialogValues) => Promise<void>
  trigger: React.ReactNode
  title: string
  submitLabel: string
}

/** `<input type="time">` yields HH:mm; the API wants TimeOnly. */
function toTimeOnly(value?: string): string | null {
  return value ? `${value}:00` : null
}

function fromTimeOnly(value: string | null): string {
  return value ? value.slice(0, 5) : ''
}

export function StoreDialog({ store, onSubmit, trigger, title, submitLabel }: StoreDialogProps) {
  const [open, setOpen] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<StoreValues>({
    resolver: zodResolver(storeSchema),
    defaultValues: store
      ? {
          name: store.name,
          address: store.address,
          openingTime: fromTimeOnly(store.openingTime),
          closingTime: fromTimeOnly(store.closingTime),
        }
      : { name: '', address: '', openingTime: '', closingTime: '' },
  })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await onSubmit({
        name: values.name,
        address: values.address,
        openingTime: toTimeOnly(values.openingTime),
        closingTime: toTimeOnly(values.closingTime),
      })
      setOpen(false)

      if (!store) {
        reset()
      }
    } catch (error) {
      const details = isApiRequestError(error) ? error.details : undefined

      if (!applyServerErrors(details, setError)) {
        setFormError(errorMessage(error))
      }
    }
  })

  return (
    <FormDialog
      trigger={trigger}
      title={title}
      submitLabel={submitLabel}
      isSubmitting={isSubmitting}
      error={formError}
      open={open}
      onOpenChange={setOpen}
      onSubmit={() => void submit()}
    >
      <TextField id="store-name" label="Name" error={errors.name} {...register('name')} />
      <TextField id="store-address" label="Address" error={errors.address} {...register('address')} />

      <FieldRow>
        <TextField id="store-opens" label="Opens" type="time" {...register('openingTime')} />
        <TextField id="store-closes" label="Closes" type="time" {...register('closingTime')} />
      </FieldRow>

      <FormError message={errors.openingTime?.message ?? errors.closingTime?.message} />
    </FormDialog>
  )
}

export { Button }
