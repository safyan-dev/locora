import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, FieldRow, FormError, TextField } from '@locora/forms'
import {
  Button,
  FormDialog,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@locora/ui'
import { MerchantType, merchantTypeLabels } from '@locora/types'
import type { Merchant } from '@locora/types'
import { merchantSchema, type MerchantValues } from '../schemas'

/** Domain-shaped values: merchantType is converted from the Select string. */
export interface MerchantDialogValues {
  name: string
  description: string
  merchantType: MerchantType
  email: string
  phoneNumber: string
  imageUrl?: string | null
}

interface MerchantDialogProps {
  /** Present when editing; absent when creating. */
  merchant?: Merchant
  onSubmit: (values: MerchantDialogValues) => Promise<void>
  trigger: React.ReactNode
  title: string
  description?: string
  submitLabel: string
}

/** One form for both create and edit, so validation and layout cannot drift apart. */
export function MerchantDialog({
  merchant,
  onSubmit,
  trigger,
  title,
  description,
  submitLabel,
}: MerchantDialogProps) {
  const [open, setOpen] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setValue,
    setError,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<MerchantValues>({
    resolver: zodResolver(merchantSchema),
    defaultValues: merchant
      ? {
          name: merchant.name,
          description: merchant.description,
          merchantType: String(merchant.merchantType) as MerchantValues['merchantType'],
          email: merchant.email,
          phoneNumber: merchant.phoneNumber,
          imageUrl: merchant.imageUrl ?? '',
        }
      : {
          name: '',
          description: '',
          merchantType: String(MerchantType.Restaurant) as MerchantValues['merchantType'],
          email: '',
          phoneNumber: '',
          imageUrl: '',
        },
  })

  const merchantType = useWatch({ control, name: 'merchantType' })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await onSubmit({
        name: values.name,
        description: values.description,
        merchantType: Number(values.merchantType),
        email: values.email,
        phoneNumber: values.phoneNumber,
        imageUrl: values.imageUrl || null,
      })
      setOpen(false)

      if (!merchant) {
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
      description={description}
      submitLabel={submitLabel}
      isSubmitting={isSubmitting}
      error={formError}
      open={open}
      onOpenChange={setOpen}
      onSubmit={() => void submit()}
    >
      <TextField
        id="merchant-name"
        label="Name"
        error={errors.name}
        {...register('name')}
      />

      <TextField
        id="merchant-description"
        label="Description"
        error={errors.description}
        {...register('description')}
      />

      <div className="space-y-1.5">
        <Label htmlFor="merchant-type">Type</Label>
        <Select
          value={merchantType}
          onValueChange={(value) =>
            setValue('merchantType', value as MerchantValues['merchantType'], { shouldValidate: true })
          }
        >
          <SelectTrigger id="merchant-type">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {[MerchantType.Restaurant, MerchantType.Grocery, MerchantType.Pharmacy].map((value) => (
              <SelectItem key={value} value={String(value)}>
                {merchantTypeLabels[value]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <FieldRow>
        <TextField
          id="merchant-email"
          label="Email"
          type="email"
          error={errors.email}
          {...register('email')}
        />
        <TextField
          id="merchant-phone"
          label="Phone"
          error={errors.phoneNumber}
          {...register('phoneNumber')}
        />
      </FieldRow>

      <TextField
        id="merchant-image-url"
        label="Image URL"
        placeholder="https://…"
        error={errors.imageUrl}
        {...register('imageUrl')}
      />

      <FormError message={errors.merchantType?.message} />
    </FormDialog>
  )
}

export { Button }
