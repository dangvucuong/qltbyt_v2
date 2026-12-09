import { BrowserRouter, Navigate, Outlet, Route, Routes, useLocation } from 'react-router-dom';
import { ProtectedRoute } from '@/components/ProtectedRoute';
import { MainLayout } from '@/layouts/MainLayout';
import { LoginPage } from '@/pages/LoginPage';
import { DashboardPage } from '@/pages/DashboardPage';
import { DeviceListPage } from '@/pages/devices/DeviceListPage';
import { DeviceDetailPage } from '@/pages/devices/DeviceDetailPage';
import { DevicePrintPage } from '@/pages/devices/DevicePrintPage';
import { DeviceFormPage } from '@/pages/devices/DeviceFormPage';
import { EventListPage } from '@/pages/events/EventListPage';
import { UsersPage } from '@/pages/admin/UsersPage';
import { MasterDataPage } from '@/pages/admin/MasterDataPage';
import { SystemLogsPage } from '@/pages/admin/SystemLogsPage';
import { PersonnelPage } from '@/pages/personnel/PersonnelPage';
import { UsageLogsPage } from '@/pages/usage/UsageLogsPage';
import { OrganizationsPage } from '@/pages/org/OrganizationsPage';
import { BiddingPage } from '@/pages/bidding/BiddingPage';
import { ReportsPage } from '@/pages/reports/ReportsPage';
import { KiemkeAssetPage } from '@/pages/reports/KiemkeAssetPage';
import { LegalDocumentsPage } from '@/pages/legal/LegalDocumentsPage';
import { WarehousePage } from '@/pages/warehouse/WarehousePage';
import { SignDocumentPage } from '@/pages/sign/SignDocumentPage';
import { ForgotPasswordPage } from '@/pages/auth/ForgotPasswordPage';
import { ResetPasswordPage } from '@/pages/auth/ResetPasswordPage';
import { ProfilePage } from '@/pages/profile/ProfilePage';
import { NotificationsPage } from '@/pages/notifications/NotificationsPage';
import { QrScanPage } from '@/pages/scan/QrScanPage';

import { useAuthStore } from '@/store/authStore';
import { canAccessPage } from '@/utils/permissions';
import { RoleEditorPage, RolesPage } from '@/pages/admin/RolesPage';

function PermissionRoute() {
  const user = useAuthStore((state) => state.user);
  const path = useLocation().pathname.replace(/\/+$/, '') || '/';
  return canAccessPage(user, path) ? <Outlet /> : <Navigate to="/profile" replace />;
}

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/reset-password" element={<ResetPasswordPage />} />
        <Route element={<ProtectedRoute />}>
          <Route element={<MainLayout />}>
            <Route element={<PermissionRoute />}>
              <Route path="/dashboard" element={<DashboardPage />} />
              <Route path="/devices" element={<DeviceListPage />} />
              <Route path="/devices/new" element={<DeviceFormPage />} />
              <Route path="/devices/:id/print/:kind" element={<DevicePrintPage />} />
              <Route path="/devices/:id/files/:fileId/sign" element={<DevicePrintPage />} />
              <Route path="/devices/:id" element={<DeviceDetailPage />} />
              <Route path="/devices/:id/edit" element={<DeviceFormPage />} />
              <Route path="/events" element={<EventListPage />} />
              <Route path="/usage-logs" element={<UsageLogsPage />} />
              <Route path="/profile" element={<ProfilePage />} />
              <Route path="/notifications" element={<NotificationsPage />} />
              <Route path="/scan-qr" element={<QrScanPage />} />
              <Route path="/asset-inventory" element={<KiemkeAssetPage />} />

                <Route path="/reports" element={<ReportsPage />} />

                <Route path="/bidding" element={<BiddingPage />} />

                <Route path="/warehouse" element={<WarehousePage />} />

                <Route path="/personnel" element={<PersonnelPage />} />
                <Route path="/legal-documents" element={<LegalDocumentsPage />} />
                <Route path="/sign-document" element={<SignDocumentPage />} />

                <Route path="/users" element={<UsersPage />} />
                <Route path="/organizations" element={<OrganizationsPage />} />
                <Route path="/admin/master" element={<MasterDataPage />} />
                <Route path="/admin/system-logs" element={<SystemLogsPage />} />
                <Route path="/admin/roles" element={<RolesPage />} />
                <Route path="/admin/roles/new" element={<RoleEditorPage key="new" />} />
                <Route path="/admin/roles/:id" element={<RoleEditorPage key="edit" />} />
            </Route>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
