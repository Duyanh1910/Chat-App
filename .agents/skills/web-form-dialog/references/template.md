# Form Dialog Template & Wiring

Full copy-paste reference for the 3-zone form dialog pattern. Load this when building a new form dialog or converting a flat dialog.

## Table of contents

1. Full dialog component template
2. Index page wiring (valtio resourceStore)
3. Detail page wiring (local open state)
4. Test scaffold

## 1. Full dialog component template

```tsx
import { type ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { toast } from 'sonner'
import { ApiProblemError, ValidationProblemError } from '@/lib/api'
import { toastProblem } from '@/lib/problem'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogBody,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import type { Entity } from '@/types/entities/Entity'
import { entityStore } from '@/lib/stores/resources/entityStore'
import { entitySchema, type EntityFormValues } from './schema'

interface EntityFormDialogProps {
  entity: Entity | null
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved?: (saved: Entity) => void | Promise<void>
}

function FieldLabel({ children, required }: { children: ReactNode; required?: boolean }) {
  return (
    <label className='text-sm font-medium leading-none'>
      {children}
      {required ? <span className='ml-0.5 text-destructive'>*</span> : null}
    </label>
  )
}

export function EntityFormDialog({
  entity,
  open,
  onOpenChange,
  onSaved,
}: EntityFormDialogProps) {
  const { t } = useTranslation(['entity', 'ui', 'form'])
  const isEditing = entity !== null

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<EntityFormValues>({
    resolver: zodResolver(entitySchema),
    values: {
      name: entity?.name ?? '',
      code: entity?.code ?? '',
      // nullable fields: '' not null, so zod union-with-z.literal('') validates
      email: entity?.email ?? '',
    },
  })

  const onSubmit = async (values: EntityFormValues) => {
    const payload = {
      name: values.name,
      code: values.code,
      email: values.email === '' ? null : values.email,
    }

    try {
      const saved = isEditing
        ? await entityStore.update(entity.id, payload)
        : await entityStore.create(payload)

      if (saved === null) {
        throw new Error('Entity save endpoint returned an empty response.')
      }

      toast.success(isEditing ? t('entity:messages.updated') : t('entity:messages.created'))

      if (onSaved) await onSaved(saved)
      onOpenChange(false)
    } catch (error) {
      if (error instanceof ValidationProblemError) {
        Object.entries(error.problem.errors).forEach(([key, messages]) => {
          setError(key as keyof EntityFormValues, { message: messages[0] })
        })
        return
      }

      if (error instanceof ApiProblemError) {
        toastProblem(error.problem)
        return
      }

      console.error('Unexpected entity save error:', error)
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined} className='max-w-[43rem] gap-0 overflow-hidden p-0'>
        <DialogHeader className='border-b px-6 py-5'>
          <DialogTitle>
            {isEditing ? t('entity:form.title_edit') : t('entity:form.title_add')}
          </DialogTitle>
          <DialogDescription>
            {entity ? entity.name : t('entity:form.subtitle_add')}
          </DialogDescription>
        </DialogHeader>

        <DialogBody>
          <form id='entity-form' onSubmit={handleSubmit(onSubmit)} className='grid gap-x-4 gap-y-5 sm:grid-cols-2'>
            <div className='space-y-2'>
              <FieldLabel required>{t('entity:form.name_label')}</FieldLabel>
              <Input id='entity-name' aria-label={t('entity:form.name_label')} {...register('name')} disabled={isSubmitting} />
              {errors.name ? <p className='text-xs text-destructive'>{t(errors.name.message as string)}</p> : null}
            </div>

            <div className='space-y-2'>
              <FieldLabel required>{t('entity:form.code_label')}</FieldLabel>
              <Input id='entity-code' aria-label={t('entity:form.code_label')} {...register('code')} disabled={isSubmitting} />
              {errors.code ? <p className='text-xs text-destructive'>{t(errors.code.message as string)}</p> : null}
            </div>

            <div className='space-y-2 sm:col-span-2'>
              <FieldLabel>{t('entity:form.email_label')}</FieldLabel>
              <Input id='entity-email' type='email' aria-label={t('entity:form.email_label')} {...register('email')} disabled={isSubmitting} />
              {errors.email ? <p className='text-xs text-destructive'>{t(errors.email.message as string)}</p> : null}
            </div>
          </form>
        </DialogBody>

        <DialogFooter>
          <Button type='button' variant='outline' onClick={() => onOpenChange(false)} disabled={isSubmitting}>
            {t('ui:action.cancel')}
          </Button>
          <Button type='submit' form='entity-form' disabled={isSubmitting}>
            {isSubmitting
              ? t('form:state.saving')
              : isEditing
                ? t('ui:action.save_changes')
                : t('ui:action.create')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
```

## 2. Index page wiring

```tsx
import { useMountEffect } from '@/hooks/use-mount-effect'
import { EntityFormDialog } from './EntityFormDialog'
import { entityStore } from '@/lib/stores/resources/entityStore'

export default function EntityIndex() {
  const s = useSnapshot(entityStore.state)

  useMountEffect(() => {
    entityStore.setDetailOpen(false)
    entityStore.setDeleteDialogOpen(false)
    entityStore.setFormOpen(false)
  })

  const actions = useMemo(() => ({
    handleView: (e: Entity) => { void navigate(`/platform/entities/${e.id}`) },
    handleEdit: (e: Entity) => { void entityStore.openFormForEditId(e.id) },
    handleDelete: (e: Entity) => { entityStore.openDelete({ id: e.id, name: e.name }) },
  }), [navigate])

  return (
    <AppLayout>
      <DataTable onAdd={entityStore.openFormForCreate} ... />
      <EntityFormDialog
        key={s.ui.selectedItem?.id ?? 'create-entity'}
        entity={s.ui.selectedItem as Entity | null}
        open={s.ui.formOpen}
        onOpenChange={entityStore.setFormOpen}
      />
      <DeleteConfirmationDialog ... />
    </AppLayout>
  )
}
```

When converting a full-page form to a modal: remove the `/{entity}/new` and `/{entity}/:id/edit` routes from `web/src/App.tsx`, delete the form page file, and update tests.

## 3. Detail page wiring (local open state)

```tsx
const [formOpen, setFormOpen] = useState(false)

<Button onClick={() => setFormOpen(true)}>
  <Pencil className='mr-2 size-3.5' />
  {t('ui:action.edit')}
</Button>

<EntityFormDialog
  key={resolvedEntity.id}
  entity={resolvedEntity}
  open={formOpen}
  onOpenChange={setFormOpen}
  onSaved={(saved) => {
    entityStore.state.ui.selectedItem = saved
    entityStore.state.item = saved
  }}
/>
```

`key={resolvedEntity.id}` is mandatory — it remounts the dialog so `useForm({ values })` picks up the loaded entity.

## 4. Test scaffold

```tsx
vi.mock('@/lib/api', () => ({
  ApiProblemError: MockApiProblemError,
  ValidationProblemError: MockValidationProblemError,
}))

vi.mock('@/lib/stores/resources/entityStore', () => ({
  entitySortOptions: [],
  entityStore: {
    state: {
      items: [entity],
      item: null,
      loading: false,
      pagination: { page: 1, per_page: 15, total: 1, has_next: false },
      search: '',
      ui: {
        currentSort: null,
        currentSortDirection: 'asc',
        activeFilters: [],
        selectedItem: null,
        formOpen: false,
        deleteDialogOpen: false,
        deleting: false,
        deleteTarget: null,
      },
    },
    create: entityCreateMock,
    fetch: entityFetchMock,
    setDetailOpen: vi.fn(),
    setDeleteDialogOpen: vi.fn(),
    setFormOpen: setFormOpenMock,
    openFormForCreate: openFormForCreateMock,
    openFormForEditId: openFormForEditIdMock,
    setPagination: vi.fn(),
    setSearch: vi.fn(),
    onSortChange: vi.fn(),
    onFilterChange: vi.fn(),
    onFilterRemove: vi.fn(),
    onClearAllFilters: vi.fn(),
    openDelete: vi.fn(),
    confirmDelete: vi.fn(),
  },
}))

describe('EntityFormDialog', () => {
  it('creates an entity and closes the dialog', async () => {
    const onOpenChange = vi.fn()
    render(<EntityFormDialog entity={null} open={true} onOpenChange={onOpenChange} />)

    await userEvent.type(screen.getByLabelText('Name'), entity.name)
    await userEvent.type(screen.getByLabelText('Code'), entity.code)
    await userEvent.click(screen.getByRole('button', { name: 'Create' }))

    await waitFor(() => {
      expect(entityCreateMock).toHaveBeenCalledWith({ name: entity.name, code: entity.code })
      expect(toastSuccessMock).toHaveBeenCalledWith('Entity created successfully.')
      expect(onOpenChange).toHaveBeenCalledWith(false)
    })
  })
})
```

Query inputs via `getByLabelText('{Label}')` — the `aria-label` on each `<Input>` makes this work. The `Create` button name comes from `ui:action.create`.
