/** Có nhập số (kể cả 0). Trống / null không tính là đã nhập. */
export function hasUsageQuantity(value: unknown): boolean {
  return value !== undefined && value !== null && value !== '';
}

export function hasAtLeastOneUsageQuantity(hours: unknown, sessions: unknown): boolean {
  return hasUsageQuantity(hours) || hasUsageQuantity(sessions);
}

export const USAGE_LOG_REQUIRED_MESSAGE = 'Nhập ít nhất Số giờ hoặc Số ca';

export const USAGE_LOG_PARTIAL_HINT =
  'Nếu ngày đã có nhật ký, trường để trống sẽ giữ số liệu cũ. Cần nhập ít nhất Số giờ hoặc Số ca.';

/** Rule Ant Design: phụ thuộc cả hai ô Số giờ và Số ca. */
export function requireHoursOrSessionsRule(form: { getFieldValue: (name: string) => unknown }) {
  return {
    validator() {
      if (!hasAtLeastOneUsageQuantity(form.getFieldValue('hours'), form.getFieldValue('sessions'))) {
        return Promise.reject(new Error(USAGE_LOG_REQUIRED_MESSAGE));
      }
      return Promise.resolve();
    },
  };
}
