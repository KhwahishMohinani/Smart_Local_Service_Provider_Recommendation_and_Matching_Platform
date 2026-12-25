import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { AdminRoute } from './auth/AdminRoute'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { ProviderRoute } from './auth/ProviderRoute'
import { AppLayout } from './layout/AppLayout'
import { ProviderProfileIndexRedirect, ProviderProfileLayout } from './layout/ProviderProfileLayout'
import { AdminAddCategoryPage } from './pages/AdminAddCategoryPage'
import { AdminCataloguePage } from './pages/AdminCataloguePage'
import { AdminCatalogueServiceFormPage } from './pages/AdminCatalogueServiceFormPage'
import { AdminProviderDetailPage } from './pages/AdminProviderDetailPage'
import { AdminProvidersPage } from './pages/AdminProvidersPage'
import { DashboardPage } from './pages/DashboardPage'
import { LoginPage } from './pages/LoginPage'
import { ProviderProfilePage } from './pages/ProviderProfilePage'
import { ProviderServicesPage } from './pages/ProviderServicesPage'
import { RegisterPage } from './pages/RegisterPage'

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route element={<ProtectedRoute />}>
            <Route element={<AppLayout />}>
              <Route path="/dashboard" element={<DashboardPage />} />
              <Route element={<AdminRoute />}>
                <Route path="/providers" element={<AdminProvidersPage />} />
                <Route path="/providers/:providerId" element={<AdminProviderDetailPage />} />
                <Route path="/catalogue" element={<AdminCataloguePage />} />
                <Route path="/catalogue/categories/Create" element={<AdminAddCategoryPage />} />
                <Route path="/catalogue/services/Create" element={<AdminCatalogueServiceFormPage />} />
                <Route path="/catalogue/services/:serviceId/edit" element={<AdminCatalogueServiceFormPage />} />
                <Route path="/verification" element={<Navigate to="/providers" replace />} />
              </Route>
              <Route element={<ProviderRoute />}>
                <Route path="/profile" element={<ProviderProfileLayout />}>
                  <Route index element={<ProviderProfileIndexRedirect />} />
                  <Route path=":section" element={<ProviderProfilePage />} />
                </Route>
                <Route path="/services" element={<ProviderServicesPage />} />
              </Route>
            </Route>
          </Route>
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
