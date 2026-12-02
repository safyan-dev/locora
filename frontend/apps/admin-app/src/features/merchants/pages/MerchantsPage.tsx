import { Plus, Store as StoreIcon } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { MerchantStatus, MerchantType, merchantStatusLabels, merchantTypeLabels } from '@locora/types'
import {
  Button,
  DataTable,
  EmptyState,
  FormDialog,
  Input,
  Label,
  MerchantStatusBadge,
  PageHeader,
  Pagination,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  type DataTableColumn,
} from '@locora/ui'
import type { Merchant } from '@locora/types'
import { useCreateMerchant, useMerchants } from '../hooks/useMerchants'

export function MerchantsPage() {
  const [page, setPage] = useState(1)
  const merchants = useMerchants(page)
  const createMerchant = useCreateMerchant()
  const [open, setOpen] = useState(false)

  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [merchantType, setMerchantType] = useState<string>(String(MerchantType.Restaurant))
  const [email, setEmail] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')

  const submit = () => {
    createMerchant.mutate(
      {
        name,
        description,
        merchantType: Number(merchantType),
        email,
        phoneNumber,
      },
      {
        onSuccess: () => {
          setOpen(false)
          setName('')
          setDescription('')
          setEmail('')
          setPhoneNumber('')
          toast.success('Merchant created')
        },
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

  const columns: DataTableColumn<Merchant>[] = [
    {
      key: 'name',
      header: 'Merchant',
      render: (merchant) => (
        <Link to={`/merchants/${merchant.id}`} className="font-medium hover:text-primary">
          {merchant.name}
        </Link>
      ),
    },
    { key: 'type', header: 'Type', render: (merchant) => merchantTypeLabels[merchant.merchantType] },
    { key: 'status', header: 'Status', render: (merchant) => <MerchantStatusBadge status={merchant.status} /> },
    {
      key: 'created',
      header: 'Created',
      hideOnMobile: true,
      render: (merchant) => new Date(merchant.createdAt).toLocaleDateString(),
    },
  ]

  return (
    <>
      <PageHeader
        title="Merchants"
        description="Merchant profiles and their current status."
        actions={
          <FormDialog
            trigger={
              <Button size="sm">
                <Plus className="size-4" />
                New merchant
              </Button>
            }
            title="Create a merchant"
            description="Merchants start Pending; the public list only shows Active merchants."
            submitLabel="Create"
            isSubmitting={createMerchant.isPending}
            open={open}
            onOpenChange={setOpen}
            onSubmit={submit}
          >
            <div className="space-y-1.5">
              <Label htmlFor="name">Name</Label>
              <Input id="name" value={name} onChange={(event) => setName(event.target.value)} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="description">Description</Label>
              <Input
                id="description"
                value={description}
                onChange={(event) => setDescription(event.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="type">Type</Label>
              <Select value={merchantType} onValueChange={setMerchantType}>
                <SelectTrigger id="type">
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

            <div className="grid gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="email">Email</Label>
                <Input id="email" type="email" value={email} onChange={(event) => setEmail(event.target.value)} />
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="phone">Phone</Label>
                <Input id="phone" value={phoneNumber} onChange={(event) => setPhoneNumber(event.target.value)} />
              </div>
            </div>
          </FormDialog>
        }
      />

      {merchants.data && merchants.data.items.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title="No merchants"
          description="Create the first merchant to get started."
        />
      ) : (
        <>
          <DataTable
            columns={columns}
            rows={merchants.data?.items ?? []}
            rowKey={(merchant) => merchant.id}
            isLoading={merchants.isLoading}
            error={merchants.error ? errorMessage(merchants.error) : null}
            onRetry={() => void merchants.refetch()}
            emptyTitle="No merchants"
          />

          {merchants.data && merchants.data.totalPages > 0 ? (
            <Pagination
              page={merchants.data.page}
              totalPages={merchants.data.totalPages}
              totalCount={merchants.data.totalCount}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}

      <p className="text-xs text-muted-foreground">
        Status values: {[MerchantStatus.Pending, MerchantStatus.Active, MerchantStatus.Suspended]
          .map((value) => merchantStatusLabels[value])
          .join(', ')}.
        No endpoint currently activates a Pending merchant.
      </p>
    </>
  )
}
