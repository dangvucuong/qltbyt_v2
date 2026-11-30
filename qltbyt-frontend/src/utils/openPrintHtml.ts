import axiosClient from '@/api/axiosClient';

export type PrintKind = 'repair' | 'handover' | 'acceptance';

export const PRINT_TITLES: Record<PrintKind, string> = {
  repair: 'Phiếu ghi nhận tình trạng (PSC)',
  handover: 'Biên bản bàn giao (BCKT)',
  acceptance: 'Phiếu ghi nhận xử lý / nghiệm thu (PNT)',
};

export function isPrintKind(value: string | undefined): value is PrintKind {
  return value === 'repair' || value === 'handover' || value === 'acceptance';
}

export function printPath(deviceId: number, kind: PrintKind) {
  if (kind === 'repair') return `/api/reports/devices/${deviceId}/print/repair`;
  if (kind === 'handover') return `/api/reports/devices/${deviceId}/print/handover`;
  return `/api/reports/devices/${deviceId}/print/acceptance`;
}

export async function fetchPrintPdf(path: string): Promise<Blob> {
  const res = await axiosClient.get(path, {
    params: { format: 'pdf' },
    responseType: 'blob',
  });
  const raw = res.data as Blob;
  if (raw.type.includes('json') || raw.type.includes('html')) {
    throw new Error('Không tạo được file PDF');
  }
  return new Blob([raw], { type: 'application/pdf' });
}