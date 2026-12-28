import { useLocation } from 'react-router-dom'
import type { PagedList } from '../api/adminDirectoryApi'
import { useAuth } from '../auth/useAuth'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { TableFilterBar } from '../components/filters/TableFilterBar'
import type { FilterDefinition } from '../components/filters/tableFilters'
import { adminDetailState } from './adminDetailOrigin'
import { useAdminList, type AdminListLoader } from './useAdminList'

const SEARCH_DELAY_MS = 300

export interface CustomerFilterState {
  customerName: string
}

interface AdminListPageProps<T> {
  title: string
  description: string
  noun: string
  filters: readonly FilterDefinition[]
  loadList: AdminListLoader<T>
  columns: DataTableColumn<T>[]
  getRowId: (row: T) => string | number
  getCustomerName?: (row: T) => string
  getRowHref?: (row: T) => string
}

export function AdminListPage<T>({
  title,
  description,
  noun,
  filters,
  loadList,
  columns,
  getRowId,
  getCustomerName,
  getRowHref,
}: AdminListPageProps<T>) {
  const { token } = useAuth()
  const location = useLocation()
  const { query, list, error, isLoading, updateFilters, clearFilters, goToPage } = useAdminList(
    token,
    loadList,
    filters,
    `Unable to load ${noun}.`,
  )

  if (!token) {
    return null
  }

  const isFiltered = Object.keys(query.filters).length > 0 || Boolean(query.customerId)
  const firstRow = list?.items[0]
  const linkedCustomer = (location.state as CustomerFilterState | null)?.customerName
  const customerLabel =
    linkedCustomer || (firstRow && getCustomerName ? getCustomerName(firstRow) : 'the selected customer')

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>{title}</h1>
          <p>{description}</p>
        </div>
      </section>

      <section className="workspace-card">
        <TableFilterBar
          filters={filters}
          values={query.filters}
          onChange={updateFilters}
          onClear={clearFilters}
          searchDelayMs={SEARCH_DELAY_MS}
        />

        {query.customerId ? (
          <div className="admin-list-customer-filter">
            <span>
              Showing {noun} for {customerLabel}
            </span>
            <button type="button" className="secondary-button" onClick={() => updateFilters({ customerId: '' })}>
              Show all customers
            </button>
          </div>
        ) : null}

        {isLoading ? <p className="table-empty">Loading {noun}...</p> : null}
        {error ? (
          <p className="form-error admin-list-error" role="alert">
            {error}
          </p>
        ) : null}
        {list ? (
          <>
            <DataTable
              columns={columns}
              rows={list.items}
              getRowId={getRowId}
              getRowHref={getRowHref}
              rowLinkState={adminDetailState({ to: `${location.pathname}${location.search}`, label: title })}
              emptyMessage={describeEmpty(list, noun, isFiltered)}
            />
            <Pagination list={list} noun={noun} onPageChange={goToPage} />
          </>
        ) : null}
      </section>
    </div>
  )
}

function Pagination<T>({
  list,
  noun,
  onPageChange,
}: {
  list: PagedList<T>
  noun: string
  onPageChange: (page: number) => void
}) {
  if (list.totalCount === 0) {
    return null
  }

  const pageCount = Math.ceil(list.totalCount / list.pageSize)
  const firstShown = (list.page - 1) * list.pageSize + 1
  const lastShown = firstShown + list.items.length - 1
  const countLabel = `${list.totalCount} ${list.totalCount === 1 ? noun.replace(/s$/, '') : noun}`
  const summary =
    list.items.length > 0 ? `Showing ${firstShown}–${lastShown} of ${countLabel}` : `${countLabel} in total`

  return (
    <nav className="admin-list-pagination" aria-label="Pagination">
      <span>{summary}</span>
      {pageCount > 1 || list.page > 1 ? (
        <div>
          <button
            type="button"
            className="secondary-button"
            disabled={list.page <= 1}
            onClick={() => onPageChange(Math.min(list.page - 1, pageCount))}
          >
            Previous
          </button>
          <span>
            Page {Math.min(list.page, pageCount)} of {pageCount}
          </span>
          <button
            type="button"
            className="secondary-button"
            disabled={list.page >= pageCount}
            onClick={() => onPageChange(list.page + 1)}
          >
            Next
          </button>
        </div>
      ) : null}
    </nav>
  )
}

function describeEmpty<T>(list: PagedList<T>, noun: string, isFiltered: boolean): string {
  if (list.totalCount > 0) {
    return `There are no ${noun} on this page.`
  }
  return isFiltered ? `No ${noun} match these filters.` : `No ${noun} yet.`
}
