import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';

export interface RoleItem {
  id: number;
  code: string;
  name: string;
  description?: string;
  isActive: boolean;
  isSystem: boolean;
  accountCount: number;
}

export interface RoleDetails extends Omit<RoleItem, 'accountCount'> {
  permissionCodes: string[];
}

export interface PermissionItem {
  code: string;
  name: string;
  group: string;
}

export const rolesKey = ['administration-roles'] as const;

export async function getRoles() {
  return (await axiosClient.get<ApiResponse<RoleItem[]>>('/api/roles')).data.data ?? [];
}

export async function getRole(id: number) {
  return (await axiosClient.get<ApiResponse<RoleDetails>>(`/api/roles/${id}`)).data.data;
}

export async function getPermissions() {
  return (await axiosClient.get<ApiResponse<PermissionItem[]>>('/api/permissions')).data.data ?? [];
}
