import { Pencil, Plus, Tags, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import {
  AvailabilityBadge,
  Button,
  ConfirmDialog,
  DataTable,
  ErrorState,
  LoadingState,
  PageHeader,
  Pagination,
  Switch,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
  type DataTableColumn,
} from '@locora/ui'
import type { Category, Product } from '@locora/types'
import { CategoryDialog, ProductDialog } from '../components/CatalogDialogs'
import { useCatalogMutations, useCategories, useStoreProducts } from '../hooks/useCatalog'

export function StoreCatalogPage() {
  const { storeId = '' } = useParams()
  const [page, setPage] = useState(1)
  const [activeCategory, setActiveCategory] = useState('all')
  const [confirmDelete, setConfirmDelete] = useState<string | null>(null)

  const categories = useCategories(storeId)
  const categoryFilter = activeCategory === 'all' ? {} : { categoryId: activeCategory }
  const products = useStoreProducts(storeId, { page, ...categoryFilter })
  const mutations = useCatalogMutations(storeId)

  const categoryList = categories.data ?? []

  const columns: DataTableColumn<Product>[] = [
    { key: 'name', header: 'Product', render: (product) => product.name },
    { key: 'price', header: 'Price', render: (product) => formatCurrency(product.price) },
    {
      key: 'availability',
      header: 'Availability',
      render: (product) => <AvailabilityBadge isAvailable={product.isAvailable} />,
    },
    {
      key: 'toggle',
      header: '',
      render: (product) => (
        <Switch
          checked={product.isAvailable}
          aria-label={`Toggle ${product.name} availability`}
          disabled={mutations.changeAvailability.isPending}
          onCheckedChange={(checked) =>
            mutations.changeAvailability.mutate(
              { id: product.id, isAvailable: checked },
              { onError: (error) => toast.error(errorMessage(error)) },
            )
          }
        />
      ),
    },
    {
      key: 'edit',
      header: '',
      render: (product) => (
        <ProductDialog
          product={product}
          categories={categoryList}
          title={`Edit ${product.name}`}
          submitLabel="Save changes"
          trigger={
            <Button size="icon" variant="ghost" aria-label={`Edit ${product.name}`}>
              <Pencil className="size-4" />
            </Button>
          }
          onSubmit={async (values) => {
            await mutations.updateProduct.mutateAsync({
              id: product.id,
              request: {
                name: values.name,
                description: values.description,
                price: values.price,
                imageUrl: values.imageUrl,
              },
            })
            toast.success('Product updated')
          }}
        />
      ),
    },
    {
      key: 'actions',
      header: '',
      render: (product) => (
        <ConfirmDialog
          trigger={
            <Button size="icon" variant="ghost" aria-label={`Delete ${product.name}`}>
              <Trash2 className="size-4" />
            </Button>
          }
          title={`Delete ${product.name}?`}
          description="This removes the product from the catalog."
          confirmLabel="Delete"
          open={confirmDelete === product.id}
          onOpenChange={(value) => setConfirmDelete(value ? product.id : null)}
          isPending={mutations.deleteProduct.isPending}
          onConfirm={() =>
            mutations.deleteProduct.mutate(product.id, {
              onSuccess: () => {
                setConfirmDelete(null)
                toast.success('Product deleted')
              },
              onError: (error) => toast.error(errorMessage(error)),
            })
          }
        />
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Catalog"
        description="Categories and products for this store."
        breadcrumb={
          <Link to={`/stores/${storeId}`} className="hover:text-foreground">
            Store
          </Link>
        }
        actions={
          <>
            <CategoryDialog
              title="Create a category"
              submitLabel="Create"
              trigger={
                <Button size="sm" variant="outline">
                  <Tags className="size-4" />
                  New category
                </Button>
              }
              onSubmit={async (values) => {
                await mutations.createCategory.mutateAsync({
                  name: values.name,
                  description: values.description ?? null,
                })
                toast.success('Category created')
              }}
            />

            <ProductDialog
              categories={categoryList}
              title="Create a product"
              submitLabel="Create"
              trigger={
                <Button size="sm">
                  <Plus className="size-4" />
                  New product
                </Button>
              }
              onSubmit={async (values) => {
                await mutations.createProduct.mutateAsync({
                  categoryId: values.categoryId,
                  name: values.name,
                  description: values.description,
                  price: values.price,
                  imageUrl: values.imageUrl,
                })
                toast.success('Product created')
              }}
            />
          </>
        }
      />

      {categories.isLoading ? (
        <LoadingState label="Loading categories…" />
      ) : categories.error ? (
        <ErrorState
          message={errorMessage(categories.error)}
          onRetry={() => void categories.refetch()}
        />
      ) : (
        <>
          {categoryList.length > 0 ? (
            <section className="space-y-2">
              <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
                Categories
              </h2>
              <ul className="divide-y divide-border rounded-control border border-border bg-card">
                {categoryList.map((category) => (
                  <CategoryRow key={category.id} category={category} />
                ))}
              </ul>
            </section>
          ) : null}

          <Tabs value={activeCategory} onValueChange={setActiveCategory}>
            <TabsList className="flex h-auto w-full flex-wrap sm:w-auto">
              <TabsTrigger value="all">All</TabsTrigger>
              {categoryList.map((category) => (
                <TabsTrigger key={category.id} value={category.id}>
                  {category.name}
                </TabsTrigger>
              ))}
            </TabsList>

            <TabsContent value={activeCategory}>
              <DataTable
                columns={columns}
                rows={products.data?.items ?? []}
                rowKey={(product) => product.id}
                isLoading={products.isLoading}
                error={products.error ? errorMessage(products.error) : null}
                onRetry={() => void products.refetch()}
                emptyTitle="No products"
                emptyDescription="Create a product to populate this store's catalog."
              />

              {products.data && products.data.totalPages > 0 ? (
                <Pagination
                  page={products.data.page}
                  totalPages={products.data.totalPages}
                  totalCount={products.data.totalCount}
                  onPageChange={setPage}
                />
              ) : null}
            </TabsContent>
          </Tabs>
        </>
      )}
    </>
  )
}

/** Own component so each row has its own mutation state. */
function CategoryRow({ category }: { category: Category }) {
  const { storeId = '' } = useParams()
  const mutations = useCatalogMutations(storeId)
  const [open, setOpen] = useState(false)

  return (
    <li className="flex items-center justify-between gap-3 px-4 py-2.5">
      <span className="text-sm">{category.name}</span>

      <div className="flex items-center gap-1">
        <CategoryDialog
          category={category}
          title={`Edit ${category.name}`}
          submitLabel="Save changes"
          trigger={
            <Button size="icon" variant="ghost" aria-label={`Edit ${category.name}`}>
              <Pencil className="size-4" />
            </Button>
          }
          onSubmit={async (values) => {
            await mutations.updateCategory.mutateAsync({
              id: category.id,
              request: { name: values.name, description: values.description ?? null },
            })
            toast.success('Category updated')
          }}
        />

        <ConfirmDialog
          trigger={
            <Button size="icon" variant="ghost" aria-label={`Delete ${category.name}`}>
              <Trash2 className="size-4" />
            </Button>
          }
          title={`Delete ${category.name}?`}
          description="A category that still contains products cannot be deleted."
          confirmLabel="Delete"
          open={open}
          onOpenChange={setOpen}
          isPending={mutations.deleteCategory.isPending}
          onConfirm={() =>
            mutations.deleteCategory.mutate(category.id, {
              onSuccess: () => {
                setOpen(false)
                toast.success('Category deleted')
              },
              onError: (error) => toast.error(errorMessage(error)),
            })
          }
        />
      </div>
    </li>
  )
}
