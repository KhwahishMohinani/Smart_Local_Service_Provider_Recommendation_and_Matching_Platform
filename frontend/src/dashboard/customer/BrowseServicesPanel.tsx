import { useCallback } from 'react'
import { Link } from 'react-router-dom'
import { getCatalogueCategories, getCatalogueServices } from '../../api/catalogueApi'
import { formatRupees } from '../../shared/formatInr'
import { useAsyncData } from '../../shared/useAsyncData'
import { DashboardEmpty, DashboardError, DashboardPanel } from '../DashboardPanel'
import { buildCategoryTiles, type CategoryTile } from './customerDashboardSummary'

export function BrowseServicesPanel({ token, canRequest }: { token: string; canRequest: boolean }) {
  const loadTiles = useCallback(() => loadCategoryTiles(token), [token])
  const { data: tiles, error, isLoading } = useAsyncData(loadTiles, 'Unable to load services.')

  return (
    <DashboardPanel
      title="Browse services"
      subtitle={canRequest ? 'Pick a category to start a request.' : 'New requests are paused until your unpaid job is settled.'}
    >
      {isLoading ? <DashboardEmpty>Loading services...</DashboardEmpty> : null}
      <DashboardError message={error} />
      {tiles?.length === 0 ? <DashboardEmpty>No services are available right now.</DashboardEmpty> : null}
      {tiles && tiles.length > 0 ? (
        <ul className="category-grid">
          {tiles.map((tile) => (
            <li key={tile.id}>
              {canRequest ? (
                <Link className="category-tile category-tile-link" to={`/requests/new?categoryId=${tile.id}`}>
                  <CategoryTileContent tile={tile} />
                </Link>
              ) : (
                <div className="category-tile">
                  <CategoryTileContent tile={tile} />
                </div>
              )}
            </li>
          ))}
        </ul>
      ) : null}
    </DashboardPanel>
  )
}

function CategoryTileContent({ tile }: { tile: CategoryTile }) {
  return (
    <>
      <strong>{tile.name}</strong>
      {tile.description ? <span className="field-hint">{tile.description}</span> : null}
      <span className="category-tile-price">From {formatRupees(tile.startingPrice)}</span>
    </>
  )
}

async function loadCategoryTiles(token: string): Promise<CategoryTile[]> {
  const [categories, services] = await Promise.all([getCatalogueCategories(token), getCatalogueServices(token)])
  return buildCategoryTiles(categories, services)
}
