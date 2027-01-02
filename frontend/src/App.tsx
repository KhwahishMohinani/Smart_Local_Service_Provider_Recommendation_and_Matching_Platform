import {
  createBrowserRouter,
  createRoutesFromElements,
  Navigate,
  Route,
  RouterProvider,
  useParams,
} from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { AdminRoute } from './auth/AdminRoute'
import { CustomerRoute } from './auth/CustomerRoute'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { ProviderRoute } from './auth/ProviderRoute'
import { UnpaidJobProvider } from './customers/UnpaidJobProvider'
import { AppLayout } from './layout/AppLayout'
import { ToastProvider } from './toast/ToastProvider'
import { ProviderProfileIndexRedirect, ProviderProfileLayout } from './layout/ProviderProfileLayout'
import { AdminAddCategoryPage } from './pages/AdminAddCategoryPage'
import { AdminBookingDetailPage } from './pages/AdminBookingDetailPage'
import { AdminBookingsPage } from './pages/AdminBookingsPage'
import { AdminCataloguePage } from './pages/AdminCataloguePage'
import { AdminCatalogueServiceFormPage } from './pages/AdminCatalogueServiceFormPage'
import { AdminCustomersPage } from './pages/AdminCustomersPage'
import { AdminProviderDetailPage } from './pages/AdminProviderDetailPage'
import { AdminProvidersPage } from './pages/AdminProvidersPage'
import { AdminRequestDetailPage } from './pages/AdminRequestDetailPage'
import { AdminRequestsPage } from './pages/AdminRequestsPage'
import { AdminUnpaidJobsPage } from './pages/AdminUnpaidJobsPage'
import { CustomerBookingDetailPage } from './pages/CustomerBookingDetailPage'
import { CustomerBookingsPage } from './pages/CustomerBookingsPage'
import { CustomerRequestFormPage } from './pages/CustomerRequestFormPage'
import { CustomerRequestStatusPage } from './pages/CustomerRequestStatusPage'
import { CustomerRequestsPage } from './pages/CustomerRequestsPage'
import { DashboardPage } from './pages/DashboardPage'
import { ForgotPasswordPage } from './pages/ForgotPasswordPage'
import { LoginPage } from './pages/LoginPage'
import { MyProfilePage } from './pages/MyProfilePage'
import { ProviderAvailabilityPage } from './pages/ProviderAvailabilityPage'
import { ProviderBookingDetailPage } from './pages/ProviderBookingDetailPage'
import { ProviderBookingsPage } from './pages/ProviderBookingsPage'
import { ProviderOffersPage } from './pages/ProviderOffersPage'
import { ProviderProfilePage } from './pages/ProviderProfilePage'
import { ProviderServicesPage } from './pages/ProviderServicesPage'
import { RegisterPage } from './pages/RegisterPage'
import { ResetPasswordPage } from './pages/ResetPasswordPage'

const router = createBrowserRouter(
  createRoutesFromElements(
    <>
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
          <Route element={<ProtectedRoute />}>
            <Route
              element={
                <UnpaidJobProvider>
                  <AppLayout />
                </UnpaidJobProvider>
              }
            >
              <Route path="/dashboard" element={<DashboardPage />} />
              <Route path="/account" element={<MyProfilePage />} />
              <Route element={<AdminRoute />}>
                <Route path="/customers" element={<AdminCustomersPage />} />
                <Route path="/admin/requests" element={<AdminRequestsPage />} />
                <Route path="/admin/requests/:requestId" element={<AdminRequestDetailPage />} />
                <Route path="/admin/bookings" element={<AdminBookingsPage />} />
                <Route path="/admin/bookings/:bookingId" element={<AdminBookingDetailPage />} />
                <Route path="/providers" element={<AdminProvidersPage />} />
                <Route path="/providers/:providerId" element={<AdminProviderDetailPage />} />
                <Route path="/catalogue" element={<Navigate to="/catalogue/services" replace />} />
                <Route
                  path="/catalogue/services"
                  element={<AdminCataloguePage key="services" section="services" />}
                />
                <Route
                  path="/catalogue/categories"
                  element={<AdminCataloguePage key="categories" section="categories" />}
                />
                <Route path="/catalogue/categories/Create" element={<AdminAddCategoryPage />} />
                <Route path="/catalogue/services/Create" element={<AdminCatalogueServiceFormPage />} />
                <Route path="/catalogue/services/:serviceId/edit" element={<AdminCatalogueServiceFormPage />} />
                <Route path="/unpaid-jobs" element={<AdminUnpaidJobsPage />} />
                <Route path="/verification" element={<Navigate to="/providers" replace />} />
              </Route>
              <Route element={<ProviderRoute />}>
                <Route path="/profile" element={<ProviderProfileLayout />}>
                  <Route index element={<ProviderProfileIndexRedirect />} />
                  <Route path=":section" element={<ProviderProfilePage />} />
                </Route>
                <Route path="/services" element={<ProviderServicesPage />} />
                <Route path="/offers" element={<ProviderOffersPage />} />
                <Route path="/jobs" element={<ProviderBookingsPage />} />
                <Route path="/jobs/:bookingId" element={<ProviderBookingDetailPage />} />
                <Route path="/availability" element={<Navigate to="/availability/weekly" replace />} />
                <Route
                  path="/availability/weekly"
                  element={<ProviderAvailabilityPage key="weekly" section="weekly" />}
                />
                <Route
                  path="/availability/time-off"
                  element={<ProviderAvailabilityPage key="time-off" section="time-off" />}
                />
              </Route>
              <Route element={<CustomerRoute />}>
                <Route path="/requests" element={<CustomerRequestsPage />} />
                <Route path="/requests/new" element={<CustomerRequestFormPage />} />
                <Route path="/requests/:requestId" element={<CustomerRequestStatusPage />} />
                <Route path="/requests/:requestId/edit" element={<CustomerRequestFormPage />} />
                <Route path="/requests/:requestId/recommendations" element={<RecommendationsRedirect />} />
                <Route path="/bookings" element={<CustomerBookingsPage />} />
                <Route path="/bookings/:bookingId" element={<CustomerBookingDetailPage />} />
              </Route>
            </Route>
          </Route>
      <Route path="*" element={<Navigate to="/login" replace />} />
    </>,
  ),
)

export default function App() {
  return (
    <AuthProvider>
      <ToastProvider>
        <RouterProvider router={router} />
      </ToastProvider>
    </AuthProvider>
  )
}

function RecommendationsRedirect() {
  const { requestId } = useParams()
  return <Navigate to={`/requests/${requestId}`} replace />
}
