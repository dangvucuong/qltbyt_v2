import type { UserInfo } from '@/types/api';

export function hasPermission(user: UserInfo | null | undefined, code: string, legacy = false): boolean {
  return Boolean(user && (user.permissionModeEnabled ? user.permissions?.includes(code) : legacy));
}

const pagePermissions: Record<string, string> = {
  '/dashboard': 'dashboard.read',
  '/devices': 'devices.read',
  '/devices/new': 'devices.create',
  '/events': 'device_events.read',
  '/usage-logs': 'usage_logs.read',
  '/notifications': 'notifications.read',
  '/scan-qr': 'devices.read',
  '/asset-inventory': 'inventory.read',
  '/reports': 'reports.read',
  '/bidding': 'bidding.read',
  '/warehouse': 'warehouse.read',
  '/personnel': 'personnel.read',
  '/legal-documents': 'legal_documents.read',
  '/sign-document': 'digital_signing.preview',
  '/organizations': 'organizations.read',
  '/admin/master': 'master_data.read',
  '/admin/system-logs': 'audit_logs.read',
  '/admin/roles': 'roles.read',
  '/users': 'users.assign_role',
};

export function canAccessPage(user: UserInfo | null | undefined, path: string): boolean {
  if (!user) return false;
  if (path.startsWith('/admin/roles/')) return Boolean(user.permissions?.includes('roles.read'));
  const code = pagePermissions[path] ?? (
    /^\/devices\/[^/]+\/edit$/.test(path) ? 'devices.update' :
    /^\/devices\/[^/]+\/files\/[^/]+\/sign$/.test(path) ? 'digital_signing.preview' :
    /^\/devices\/[^/]+\/print\//.test(path) ? 'devices.print' :
    /^\/devices\/[^/]+$/.test(path) ? 'devices.read' : undefined
  );
  if (path === '/users' || path === '/admin/roles') return Boolean(code && user.permissions?.includes(code));
  if (user.permissionModeEnabled) {
    return !code || Boolean(user.permissions?.includes(code)) ||
      (code === 'devices.print' && Boolean(user.permissions?.includes('digital_signing.preview')));
  }
  if (path === '/reports') return canAccessReports(user);
  if (path === '/warehouse') return canAccessWarehouse(user);
  if (path === '/bidding') return canAccessBidding(user);
  if (['/personnel', '/legal-documents', '/sign-document'].includes(path)) return canAccessOperations(user);
  if (['/organizations', '/admin/master', '/admin/system-logs'].includes(path)) return canAccessAdmin(user);
  return true;
}

/**
 * Phân quyền theo LoaiTK legacy (taikhoan.aspx / main.master):
 * 0 = Ban lãnh đạo, 1 = Tổ kho thiết bị, 2 = Kỹ sư khu vực, 3 = Nhân viên mạng lưới
 */
export function getAccountType(user?: UserInfo | null): number {
  if (user?.accountType == null) {
    if (user?.role === 'Admin') return 0;
    if (user?.role === 'Technician') return 1;
    return 3;
  }
  return Number(user.accountType);
}

/** Kiểm kê tài sản (baocaoTS) — mọi role */
export function canAccessAssetInventory(_user?: UserInfo | null): boolean {
  return true;
}

/** Số liệu tổng hợp /reports (baocao) — LoaiTK 0,1,2; chặn 3 */
export function canAccessReports(user?: UserInfo | null): boolean {
  if (!user) return false;
  if (user.permissionModeEnabled) return hasPermission(user, 'reports.read');
  if (user.role === 'Admin' || user.role === 'Technician') return true;
  return getAccountType(user) <= 2;
}

/** Gói thầu — LoaiTK 0,1 */
export function canAccessBidding(user?: UserInfo | null): boolean {
  if (!user) return false;
  if (user.permissionModeEnabled) return hasPermission(user, 'bidding.read');
  if (user.role === 'Admin' || user.role === 'Technician') return true;
  return getAccountType(user) <= 1;
}

/** Kho TVT — LoaiTK 0 hoặc 3 (Nhaphanghoa/baocaokho cũ) */
export function canAccessWarehouse(user?: UserInfo | null): boolean {
  if (!user) return false;
  if (user.permissionModeEnabled) return hasPermission(user, 'warehouse.read');
  if (user.role === 'Admin') return true;
  const t = getAccountType(user);
  return t === 0 || t === 3;
}

/** Nhân sự / hồ sơ / ký số — Ban lãnh đạo + Tổ kho */
export function canAccessOperations(user?: UserInfo | null): boolean {
  if (!user) return false;
  return user.role === 'Admin' || user.role === 'Technician' || getAccountType(user) <= 1;
}

/** Tài khoản, danh mục, đơn vị, nhật ký hệ thống */
export function canAccessAdmin(user?: UserInfo | null): boolean {
  if (!user) return false;
  return user.role === 'Admin' || getAccountType(user) === 0;
}

export const ACCOUNT_TYPE_OPTIONS = [
  { value: 0, label: 'Ban lãnh đạo' },
  { value: 1, label: 'Tổ kho, thiết bị' },
  { value: 2, label: 'Kỹ sư khu vực' },
  { value: 3, label: 'Nhân viên mạng lưới' },
] as const;
