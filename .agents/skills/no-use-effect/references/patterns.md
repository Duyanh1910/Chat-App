# No useEffect Patterns

Use this reference when replacing or reviewing effect-driven component logic.

## Decision checklist

1. Can the value be computed from props or state during render
2. Is the work triggered by a user action
3. Is the code fetching remote data
4. Is the code subscribing to an external store
5. Does state need a clean restart when an identifier changes
6. Is the behavior true mount-only external synchronization

If the answer is yes, use the matching pattern below instead of `useEffect`.

## Preferred replacements

### Derive state

Bad:

```tsx
const [fullName, setFullName] = useState('');
useEffect(() => {
  setFullName(`${firstName} ${lastName}`);
}, [firstName, lastName]);
```

Good:

```tsx
const fullName = `${firstName} ${lastName}`;
```

### Memoize expensive derived work

```tsx
const visibleTodos = useMemo(() => getFilteredTodos(todos, filter), [todos, filter]);
```

### Keep procedural flows in handlers

Bad:

```tsx
const [shouldSubmit, setShouldSubmit] = useState(false);
useEffect(() => {
  if (shouldSubmit) {
    submitForm();
    setShouldSubmit(false);
  }
}, [shouldSubmit]);
```

Good:

```tsx
function handleSubmit(): void {
  submitForm();
}
```

### Use data-fetching primitives

Bad:

```tsx
useEffect(() => {
  fetchProject(projectId).then(setProject);
}, [projectId]);
```

Good:

```tsx
const { data: project } = useQuery({
  queryKey: ['project', projectId],
  queryFn: () => fetchProject(projectId),
});
```

### Reset with `key`

Bad:

```tsx
useEffect(() => {
  setDraft('');
}, [projectId]);
```

Good:

```tsx
return <ProjectEditor key={projectId} projectId={projectId} />;
```

### Use `useMountEffect` for mount-only external sync

```tsx
import { useMountEffect } from '@/hooks/use-mount-effect';

useMountEffect(() => {
  connectWidget();

  return () => {
    disconnectWidget();
  };
});
```

### Use `useSyncExternalStore` for subscriptions

```tsx
const isOnline = useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
```
