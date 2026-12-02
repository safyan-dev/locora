import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { errorMessage, isApiRequestError } from '@locora/api-client'
import { applyServerErrors, TextField } from '@locora/forms'
import {
  FormDialog,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@locora/ui'
import type { Category, Product } from '@locora/types'
import { categorySchema, productSchema, type CategoryValues, type ProductValues } from '@/features/merchants/schemas'

export function CategoryDialog({
  category,
  onSubmit,
  trigger,
  title,
  submitLabel,
}: {
  category?: Category
  onSubmit: (values: CategoryValues) => Promise<void>
  trigger: React.ReactNode
  title: string
  submitLabel: string
}) {
  const [open, setOpen] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CategoryValues>({
    resolver: zodResolver(categorySchema),
    defaultValues: category
      ? { name: category.name, description: category.description ?? '' }
      : { name: '', description: '' },
  })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await onSubmit(values)
      setOpen(false)

      if (!category) {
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
      <TextField id="category-name" label="Name" error={errors.name} {...register('name')} />
      <TextField
        id="category-description"
        label="Description"
        error={errors.description}
        {...register('description')}
      />
    </FormDialog>
  )
}

export function ProductDialog({
  product,
  categories,
  onSubmit,
  trigger,
  title,
  submitLabel,
}: {
  product?: Product
  categories: readonly Category[]
  onSubmit: (values: {
    name: string
    description: string
    price: number
    categoryId: string
    imageUrl: string | null
  }) => Promise<void>
  trigger: React.ReactNode
  title: string
  submitLabel: string
}) {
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
  } = useForm<ProductValues>({
    resolver: zodResolver(productSchema),
    defaultValues: product
      ? {
          name: product.name,
          description: product.description,
          price: String(product.price),
          categoryId: product.categoryId,
          imageUrl: product.imageUrl ?? '',
        }
      : {
          name: '',
          description: '',
          price: '',
          categoryId: categories[0]?.id ?? '',
          imageUrl: '',
        },
  })

  const categoryId = useWatch({ control, name: 'categoryId' })

  const submit = handleSubmit(async (values) => {
    setFormError(null)

    try {
      await onSubmit({ ...values, price: Number(values.price), imageUrl: values.imageUrl || null })
      setOpen(false)

      if (!product) {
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
      <TextField id="product-name" label="Name" error={errors.name} {...register('name')} />
      <TextField
        id="product-description"
        label="Description"
        error={errors.description}
        {...register('description')}
      />
      <TextField
        id="product-price"
        label="Price"
        type="number"
        step="0.01"
        error={errors.price}
        {...register('price')}
      />

      <TextField
        id="product-image-url"
        label="Image URL"
        placeholder="https://…"
        error={errors.imageUrl}
        {...register('imageUrl')}
      />

      <div className="space-y-1.5">
        <Label htmlFor="product-category">Category</Label>
        {categories.length === 0 ? (
          <p className="text-xs text-destructive">Create a category first.</p>
        ) : (
          <Select
            value={categoryId}
            onValueChange={(value) => setValue('categoryId', value, { shouldValidate: true })}
          >
            <SelectTrigger id="product-category">
              <SelectValue placeholder="Choose a category" />
            </SelectTrigger>
            <SelectContent>
              {categories.map((category) => (
                <SelectItem key={category.id} value={category.id}>
                  {category.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        )}
        {errors.categoryId ? (
          <p className="text-xs text-destructive">{errors.categoryId.message}</p>
        ) : null}
      </div>

    </FormDialog>
  )
}
