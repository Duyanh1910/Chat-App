---
name: web-form-dialog
description: Create and refactor create/edit entity forms in web/ as balanced 3-zone modal dialogs (header / body / footer with border separators) using the project's DialogBody/DialogFooter primitives, react-hook-form + zod, valtio resourceStore formOpen/openFormForCreate/openFormForEditId/setFormOpen, and the project's ApiProblemError/ValidationProblemError error contract. Use when building a new entity form modal, converting a full-page form to a modal, refactoring an existing flat shadcn Dialog into the 3-zone layout, or wiring a form dialog into an index/detail page. Applies to React + shadcn + valtio code under web/src/pages/.
---

# Web Form Dialog

Build create/edit entity forms in `web/` as 3-zone modal dialogs, not flat `space-y-4` forms. The 3-zone layout (header / body / footer with border separators) is the project standard; flat dialogs are considered legacy.

## Anatomy

```
DialogContent(p-0 gap-0 overflow-hidden max-w-[43rem])
├─ DialogHeader(border-b px-6 py-5): DialogTitle + DialogDescription
├─ DialogBody(px-6 py-6): <form id='{entity}-form'> grid sm:grid-cols-2 gap-x-4 gap-y-5
└─ DialogFooter(border-t px-6 py-4): Cancel (outline) + Submit (form='{entity}-form')
```

`DialogContent` MUST set `p-0 gap-0 overflow-hidden` so the header/body/footer borders span edge-to-edge. The submit button lives in `DialogFooter` (outside the `<form>` element) and references the form via `form='{entity}-form'`.

## Required imports

```tsx
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { toast } from 'sonner'
import { ApiProblemError, ValidationProblemError } from '@/lib/api'
import { toastProblem } from '@/lib/problem'
import { Button } from '@/components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
```

`DialogBody` and `DialogFooter` are project primitives in `web/src/components/ui/dialog.tsx`. If absent, stop — they must exist before building a form dialog.

## Field conventions

- Required field: `<FieldLabel required>` renders `*` in `text-destructive`. Optional field: `<FieldLabel>` (no star).
- Every `<Input>` gets `id='{entity}-{field}'` and `aria-label={t('{entity}:form.{field}_label')}` — `aria-label` is how tests query via `getByLabelText`.
- Error: `{errors.field ? <p className='text-xs text-destructive'>{t(errors.field.message as string)}</p> : null}` immediately under the input.
- Full-width field (e.g. address): wrap in `className='space-y-2 sm:col-span-2'`.
- `FieldLabel` helper:

```tsx
function FieldLabel({ children, required }: { children: ReactNode; required?: boolean }) {
  return (
    <label className='text-sm font-medium leading-none'>
      {children}
      {required ? <span className='ml-0.5 text-destructive'>*</span> : null}
    </label>
  )
}
```

## Form setup

```tsx
const isEditing = entity !== null
const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm<FormValues>({
  resolver: zodResolver(schema),
  values: { /* entity?.field ?? '' for every field */ },
})
```

Use `entity?.field ?? ''` (not `null`) for nullable fields so zod union-with-`z.literal('')` schemas validate. Disable all inputs + buttons with `isSubmitting`.

## Submit + error contract

```tsx
const onSubmit = async (values: FormValues) => {
  const payload = { /* map '' -> null for nullable API fields */ }
  try {
    const saved = isEditing ? await store.update(entity.id, payload) : await store.create(payload)
    if (saved === null) throw new Error('{Entity} save endpoint returned an empty response.')
    toast.success(isEditing ? t('{entity}:messages.updated') : t('{entity}:messages.created'))
    if (onSaved) await onSaved(saved)
    onOpenChange(false)
  } catch (error) {
    if (error instanceof ValidationProblemError) {
      Object.entries(error.problem.errors).forEach(([key, messages]) => {
        setError(key as keyof FormValues, { message: messages[0] })
      })
      return
    }
    if (error instanceof ApiProblemError) { toastProblem(error.problem); return }
    console.error('Unexpected {entity} save error:', error)
  }
}
```

Do NOT rethrow unknown errors. `ValidationProblemError` → field errors; `ApiProblemError` → toast; otherwise log only.

## Props

```tsx
interface {Entity}FormDialogProps {
  entity: {Entity} | null          // null = create mode
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved?: (saved: {Entity}) => void | Promise<void>
}
```

## Wiring into parent

Use the valtio `resourceStore` form helpers — never manage `open` state locally for index pages.

```tsx
// pages/{entity}/index.tsx
useMountEffect(() => { store.setFormOpen(false) /* + setDetailOpen/setDeleteDialogOpen */ })

const actions = useMemo(() => ({
  handleEdit: (e: Entity) => { void store.openFormForEditId(e.id) },
}), [])

<DataTable onAdd={store.openFormForCreate} ... />
<{Entity}FormDialog
  key={s.ui.selectedItem?.id ?? 'create-{entity}'}
  entity={s.ui.selectedItem as Entity | null}
  open={s.ui.formOpen}
  onOpenChange={store.setFormOpen}
/>
```

The `key` prop is mandatory — it remounts the dialog between entities so `useForm({ values })` resets. Detail pages may use local `useState` for `open` and pass `onSaved` to refresh `selectedItem`:

```tsx
// pages/{entity}/{Entity}DetailPage.tsx
const [formOpen, setFormOpen] = useState(false)
<Button onClick={() => setFormOpen(true)}>{t('ui:action.edit')}</Button>
<{Entity}FormDialog
  key={resolvedEntity.id}
  entity={resolvedEntity}
  open={formOpen}
  onOpenChange={setFormOpen}
  onSaved={(saved) => { store.state.ui.selectedItem = saved; store.state.item = saved }}
/>
```

## i18n keys (reuse, do not add new)

- Title: `{entity}:form.title_add` / `{entity}:form.title_edit`
- Subtitle: `{entity}:form.subtitle_add`
- Field labels: `{entity}:form.{field}_label`
- Toasts: `{entity}:messages.created` / `{entity}:messages.updated`
- Actions: `ui:action.cancel` / `ui:action.create` / `ui:action.save_changes`
- Saving state: `form:state.saving`

If a key is missing, add it to all three locales (`en`, `vi`, `ko`) in one pass and run `pnpm i18n:status`.

## Width

Default `max-w-[43rem]` (~688px). For long forms use `max-w-2xl` (672px) or `max-w-3xl` (768px) — only widen when fields need it. Never exceed `max-w-3xl` for a form dialog.

## Verify after every change

```bash
cd web && tsgo -b
cd web && pnpm lint
cd web && pnpm test
```

## Reference

Load [references/template.md](references/template.md) for the full copy-paste dialog template, a complete index-page wiring example, and the test scaffold.
