import type { CreateLegalDocumentPayload } from '@/types/phase3';

export const LEGAL_DOCUMENT_REQUIRED_MESSAGE = 'Nhập ít nhất thiết bị hoặc một thông tin hồ sơ';

function hasText(value: unknown): boolean {
  return typeof value === 'string' && value.trim() !== '' && value.trim() !== '0';
}

/** Khớp rule API: không lưu dòng trống vì bảng hồ sơ không có trạng thái bản nháp. */
export function hasLegalDocumentContent(values: Partial<CreateLegalDocumentPayload>): boolean {
  if (hasText(values.deviceCodes) && values.deviceCodes?.trim() !== '0') return true;
  if (values.priceWithVat != null || values.priceWithoutVat != null) return true;

  return [
    values.inspectionCertificate,
    values.importPermit,
    values.importPermitExpiry,
    values.circulationPermit,
    values.circulationPermitExpiry,
    values.certificateOfOrigin,
    values.qualityCertificate,
    values.manufactureYear,
    values.customsDeclaration,
    values.packingList,
    values.billOfLading,
    values.importInvoice,
    values.salesInvoice,
    values.biddingInfo,
    values.depreciationInfo,
    values.fundingSource,
  ].some((value) => typeof value === 'string' && value.trim() !== '');
}

export function requireLegalDocumentContent(form: { getFieldValue: (name: string) => unknown }) {
  return {
    validator() {
      const values: Partial<CreateLegalDocumentPayload> = {
        deviceCodes: form.getFieldValue('deviceCodes') as string | undefined,
        inspectionCertificate: form.getFieldValue('inspectionCertificate') as string | undefined,
        importPermit: form.getFieldValue('importPermit') as string | undefined,
        importPermitExpiry: form.getFieldValue('importPermitExpiry') as string | undefined,
        circulationPermit: form.getFieldValue('circulationPermit') as string | undefined,
        circulationPermitExpiry: form.getFieldValue('circulationPermitExpiry') as string | undefined,
        biddingInfo: form.getFieldValue('biddingInfo') as string | undefined,
        fundingSource: form.getFieldValue('fundingSource') as string | undefined,
        depreciationInfo: form.getFieldValue('depreciationInfo') as string | undefined,
        priceWithVat: form.getFieldValue('priceWithVat') as number | undefined,
        priceWithoutVat: form.getFieldValue('priceWithoutVat') as number | undefined,
      };
      if (!hasLegalDocumentContent(values)) {
        return Promise.reject(new Error(LEGAL_DOCUMENT_REQUIRED_MESSAGE));
      }
      return Promise.resolve();
    },
  };
}
