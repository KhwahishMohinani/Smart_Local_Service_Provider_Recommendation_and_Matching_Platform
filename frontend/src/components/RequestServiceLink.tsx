import { Plus } from 'lucide-react'
import { Link } from 'react-router-dom'
import { requestFormState, type RequestFormOrigin } from '../customers/requestFormOrigin'

export function RequestServiceLink({ origin }: { origin: RequestFormOrigin }) {
  return (
    <Link className="primary-link" to="/requests/new" state={requestFormState(origin)}>
      <Plus size={18} aria-hidden="true" />
      Request a service
    </Link>
  )
}
