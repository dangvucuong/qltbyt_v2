import type { OrganizationItem } from '@/types/api';

/** Options Ant Design Select: hiển thị tên khoa/phòng, value = ID. */
export function toOrgSelectOptions(orgs: OrganizationItem[] | undefined | null) {
  return (orgs ?? []).map((o) => ({
    value: o.id,
    label: (o.name?.trim() || `Đơn vị #${o.id}`),
  }));
}

/** Parse MaDV legacy ("1;2" hoặc "1,2,3") → mảng ID. */
export function parseMaDvToIds(raw?: string | null): number[] {
  if (!raw?.trim()) return [];
  return raw
    .split(/[;,]/)
    .map((s) => Number(s.trim()))
    .filter((n) => Number.isFinite(n) && n > 0);
}

/** Ghép ID đơn vị thành chuỗi MaDV chuẩn "1;2;3". */
export function formatMaDv(ids: number[] | undefined | null): string {
  if (!ids?.length) return '';
  return [...new Set(ids.filter((n) => Number.isFinite(n) && n > 0))].join(';');
}
