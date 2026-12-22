# ListPage: the shared list-page pattern (S0.7)

One pattern for every admin list: a title and an Add button, search and filters, a server-paged table, a drawer
with the create/edit form, and a confirmation before a delete. A new list page is its columns, a form and a few
API functions (target: under 2 hours).

```
src/components/ListPage/
  index.tsx                 ListPage component (no state, no API calls)
  hooks/useListPage.ts      all state: paged list, filters, drawer, delete, toasts
  ConfirmRemoveDialog.tsx   the "are you sure" step
  interfaces/index.ts       every props and state type
```

`src/hooks/usePagedList.ts` does the paging, the debounced search and the stale-response handling. It gained one
option, `filterKey`: a change goes back to page 1 and keeps the search text.

## Build a page

Follow the feature anatomy of `Core.Client/CLAUDE.md`: a page shell, one hook, an interfaces file and a form
section. The reference is `src/features/list-page-demo` (route `/list-page-demo`, roles; super admin).

1. **Hook**: call `useListPage` (`@/components/ListPage/hooks/useListPage`) with the API functions.

    ```ts
    const state = useListPage<IFoo, FooValues, FooFilters>({
        getId: (foo) => foo.id,
        getName: (foo) => foo.name,
        initialFilters: { status: '' },
        fetchPage: ({ page, pageSize, search, filters }) =>
            apiGetFoos({ page, pageSize, search, status: filters.status }),
        create: (values) => apiCreateFoo(values),
        update: (foo, values) => apiUpdateFoo(foo.id, values),
        remove: (foo) => apiDeleteFoo(foo.id),
        labels: FOO_LABELS, // a constant outside the component
    })
    ```

    `fetchPage` must return the server envelope `{ items, page, pageSize, totalCount, totalPages }` (`PagedResult`, see
    `src/infrastructure/api/utils/paging.ts`). Leave out `create`, `update` or `remove` and its button disappears (use
    that while a backend route is flagged `comingSoon`; pass `enabled: false` to make no request at all).

2. **Columns**: a `ColumnDef<T>[]`. The Edit and Delete buttons are added as a last column.

3. **Form**: a section that gets `{ item, isSubmitting, onSubmit, onCancel }`. `item` is null when creating.
   `onSubmit(values)` resolves `true` when saved (the drawer closes and the list reloads) or `false` when the server
   refused: the drawer stays open with the typed values and the error is shown as a toast.

4. **Page shell**:

    ```tsx
    <ListPage
        title="Foos"
        state={state}
        columns={columns}
        filtersSlot={
            <StatusFilter
                value={state.filters.status}
                onChange={(status) => state.setFilters({ status })}
            />
        }
        renderForm={(context) => <FooForm {...context} />}
    />
    ```

## Behaviour to know

- A filter change goes to page 1 and keeps the search; a search goes to page 1; deleting the last row of the
  last page shows the new last page.
- Success toasts and the server's error message come from `labels` and `showApiErrorToast`. Pass translated
  labels; any key left out is English.
- Column sorting is not part of it: the list endpoints sort on the server and take no sort parameter yet.
- `rowActions(item)` adds extra buttons before Edit and Delete. `drawerWidth` and `pageSizes` are optional.
- Nothing here calls the API itself, so the generated client (#66) plugs in by changing the functions you pass.
- Define `labels` outside the component (a constant) or memoize them. An object literal written inside the hook
  call is a new object every render, which rebuilds the callbacks and the table columns each time.
- Under `manualSorting` a column with an `accessorKey` shows sort arrows that do nothing (the server does the
  sorting and takes no sort parameter yet). Give such columns `enableSorting: false`. Columns with only an `id`
  and a `cell`, as in the demo, have no arrows.
- A second submit while a save is in flight (a fast double Enter) is ignored, and the drawer ignores close
  requests (overlay, Esc, close button) until the save has answered.
- A failed load shows an error message with a "Try again" button (`labels.loadFailed`, `labels.retry`) instead of an
  empty table. `usePagedList` returns the error as `error`; the other lists that use it are unchanged.
- The delete dialog cannot be closed (X, Esc, overlay) while the delete is running.
- Cursor-paged endpoints (for example `GET /services`) take no `page` or `search` and answer a cursor, not
  `PagedResult`. Pass `searchable={false}` to hide the search box. The table still needs a `PagedResult`, so for
  now read the cursor pages in `fetchPage` into one page, or wait for a cursor variant of the hook.
