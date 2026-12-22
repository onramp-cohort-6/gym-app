import { useMemo } from 'react'
import { PiPencilDuotone, PiPlusDuotone, PiTrashDuotone } from 'react-icons/pi'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import DataTable from '@/kit/shared/DataTable'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Drawer from '@/kit/ui/Drawer'
import Tooltip from '@/kit/ui/Tooltip'
import { PagedSearch } from '@/components/PagedFooter'
import ConfirmRemoveDialog from './ConfirmRemoveDialog'
import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageProps } from './interfaces'

/**
 * The shared admin list page: title and Add button, search and filters, a server-paged table with Edit and
 * Delete per row, a drawer for the create/edit form and a confirmation before a delete. All state comes from
 * `useListPage`; the page itself holds none. See README.md in this folder.
 */
function ListPage<T, TValues, TFilters extends object = Record<string, never>>({
    title,
    state,
    columns,
    renderForm,
    filtersSlot,
    rowActions,
    drawerWidth = 480,
    searchable = true,
    pageSizes = [10, 20, 50, 100],
}: ListPageProps<T, TValues, TFilters>) {
    const { list, drawer, removal, labels, canCreate, canEdit, canRemove } =
        state
    const { openEdit } = drawer
    // Closing mid-save would lose the typed values if the server then refuses, so it waits for the answer.
    const closeDrawer = () => {
        if (!drawer.isSubmitting) drawer.close()
    }
    const openRemoval = removal.open

    const hasActions = canEdit || canRemove || Boolean(rowActions)
    const allColumns: ColumnDef<T>[] = useMemo(
        () =>
            hasActions
                ? [
                      ...columns,
                      {
                          id: 'actions',
                          header: '',
                          cell: ({ row }) => (
                              <div className="flex items-center justify-end gap-1">
                                  {rowActions?.(row.original)}
                                  {canEdit && (
                                      <Tooltip title={labels.edit}>
                                          <Button
                                              size="sm"
                                              variant="plain"
                                              icon={<PiPencilDuotone />}
                                              aria-label={labels.edit}
                                              onClick={() =>
                                                  openEdit(row.original)
                                              }
                                          />
                                      </Tooltip>
                                  )}
                                  {canRemove && (
                                      <Tooltip title={labels.remove}>
                                          <Button
                                              size="sm"
                                              variant="plain"
                                              icon={<PiTrashDuotone />}
                                              aria-label={labels.remove}
                                              onClick={() =>
                                                  openRemoval(row.original)
                                              }
                                          />
                                      </Tooltip>
                                  )}
                              </div>
                          ),
                      },
                  ]
                : columns,
        [
            columns,
            hasActions,
            rowActions,
            canEdit,
            canRemove,
            labels,
            openEdit,
            openRemoval,
        ],
    )

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>{title}</h3>
                {canCreate && (
                    <Button
                        variant="solid"
                        icon={<PiPlusDuotone />}
                        onClick={drawer.openCreate}
                    >
                        {labels.add}
                    </Button>
                )}
            </div>
            <AdaptiveCard>
                <div className="mb-4 flex flex-wrap items-center gap-2">
                    {searchable && (
                        <PagedSearch
                            className="max-w-xs"
                            value={list.searchInput}
                            placeholder={labels.searchPlaceholder}
                            onChange={list.setSearchInput}
                        />
                    )}
                    {filtersSlot}
                </div>
                {list.error !== null && !list.isLoading ? (
                    <Alert showIcon type="danger" title={labels.loadFailed}>
                        <Button size="sm" onClick={list.reload}>
                            {labels.retry}
                        </Button>
                    </Alert>
                ) : (
                    <DataTable
                        columns={allColumns}
                        data={list.items}
                        loading={list.isLoading}
                        noData={!list.isLoading && list.items.length === 0}
                        pageSizes={pageSizes}
                        pagingData={{
                            total: list.totalCount,
                            pageIndex: list.page,
                            pageSize: list.pageSize,
                        }}
                        onPaginationChange={list.setPage}
                        onSelectChange={state.setPageSize}
                    />
                )}
            </AdaptiveCard>

            <Drawer
                isOpen={drawer.isOpen}
                width={drawerWidth}
                title={drawer.item ? labels.editTitle : labels.createTitle}
                onClose={closeDrawer}
                onRequestClose={closeDrawer}
            >
                {drawer.isOpen &&
                    renderForm({
                        item: drawer.item,
                        isSubmitting: drawer.isSubmitting,
                        onSubmit: state.submit,
                        onCancel: drawer.close,
                    })}
            </Drawer>

            <ConfirmRemoveDialog
                isOpen={removal.item !== null}
                title={labels.removeTitle}
                message={
                    removal.item
                        ? labels.removeMessage(state.getName(removal.item))
                        : ''
                }
                confirmText={labels.remove}
                cancelText={labels.cancel}
                isRemoving={removal.isRemoving}
                onConfirm={() => void removal.confirm()}
                onCancel={removal.close}
            />
        </Container>
    )
}

export default ListPage
