import { Plus, Tags, Trash2 } from 'lucide-react'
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
  FormDialog,
  Input,
  Label,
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
import type { Product } from '@locora/types'
import { useCatalogMutations, useCategories, useStoreProducts } from '../hooks/useCatalog'

export function StoreCatalogPage() {
  const { storeId = '' } = useParams()
  const [page, setPage] = useState(1)
  const [activeCategory, setActiveCategory] = useState('all')

  const categories = useCategories(storeId)
  const categoryFilter = activeCategory === 'all' ? {} : { categoryId: activeCategory }
  const products = useStoreProducts(storeId, { page, ...categoryFilter })
  const mutations = useCatalogMutations(storeId)

  const [categoryOpen, setCategoryOpen] = useState(false)
  const [categoryName, setCategoryName] = useState('')

  const [productOpen, setProductOpen] = useState(false)
  const [productName, setProductName] = useState('')
  const [productDescription, setProductDescription] = useState('')
  const [productPrice, setProductPrice] = useState('')
  const [productCategory, setProductCategory] = useState('')
  const [confirmDelete, setConfirmDelete] = useState<string | null>(null)

  const columns: DataTableColumn<Product>[] = [
    { key: 'name', header: 'Product', render: (product) => product.name },
    {
      key: 'price',
      header: 'Price',
      render: (product) => formatCurrency(product.price),
    },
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

  const createCategory = () => {
    mutations.createCategory.mutate(
      { name: categoryName, description: null },
      {
        onSuccess: () => {
          setCategoryOpen(false)
          setCategoryName('')
          toast.success('Category created')
        },
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

  const createProduct = () => {
    const price = Number(productPrice)

    if (!Number.isFinite(price) || price <= 0) {
      toast.error('Price must be greater than zero.')
      return
    }

    mutations.createProduct.mutate(
      {
        categoryId: productCategory,
        name: productName,
        description: productDescription,
        price,
        imageUrl: null,
      },
      {
        onSuccess: () => {
          setProductOpen(false)
          setProductName('')
          setProductDescription('')
          setProductPrice('')
          toast.success('Product created')
        },
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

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
            <FormDialog
              trigger={
                <Button size="sm" variant="outline">
                  <Tags className="size-4" />
                  New category
                </Button>
              }
              title="Create a category"
              submitLabel="Create"
              isSubmitting={mutations.createCategory.isPending}
              open={categoryOpen}
              onOpenChange={setCategoryOpen}
              onSubmit={createCategory}
            >
              <div className="space-y-1.5">
                <Label htmlFor="category-name">Name</Label>
                <Input
                  id="category-name"
                  value={categoryName}
                  onChange={(event) => setCategoryName(event.target.value)}
                />
              </div>
            </FormDialog>

            <FormDialog
              trigger={
                <Button size="sm">
                  <Plus className="size-4" />
                  New product
                </Button>
              }
              title="Create a product"
              submitLabel="Create"
              isSubmitting={mutations.createProduct.isPending}
              open={productOpen}
              onOpenChange={setProductOpen}
              onSubmit={createProduct}
            >
              <div className="space-y-1.5">
                <Label htmlFor="product-name">Name</Label>
                <Input
                  id="product-name"
                  value={productName}
                  onChange={(event) => setProductName(event.target.value)}
                />
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="product-description">Description</Label>
                <Input
                  id="product-description"
                  value={productDescription}
                  onChange={(event) => setProductDescription(event.target.value)}
                />
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="product-price">Price</Label>
                <Input
                  id="product-price"
                  type="number"
                  step="0.01"
                  value={productPrice}
                  onChange={(event) => setProductPrice(event.target.value)}
                />
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="product-category">Category id</Label>
                <Input
                  id="product-category"
                  value={productCategory}
                  onChange={(event) => setProductCategory(event.target.value)}
                  placeholder="Select a category id from the tabs"
                />
                <p className="text-xs text-muted-foreground">
                  Available: {(categories.data ?? []).map((category) => category.name).join(', ') || 'none yet'}
                </p>
              </div>
            </FormDialog>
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
        <Tabs value={activeCategory} onValueChange={setActiveCategory}>
          <TabsList>
            <TabsTrigger value="all">All</TabsTrigger>
            {(categories.data ?? []).map((category) => (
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
      )}
    </>
  )
}
