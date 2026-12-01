import axios from 'axios';

function vietnameseText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.normalize('NFC').trim();
  return /[À-ỹĐđ]/u.test(text) ? text : null;
}

function fromBody(data: unknown): string | null {
  if (!data || typeof data !== 'object') return null;
  const body = data as { message?: unknown; errors?: unknown };
  const details = Array.isArray(body.errors)
    ? body.errors.map(vietnameseText).filter((item): item is string => item !== null)
    : [];
  return details.length ? [...new Set(details)].join('; ') : vietnameseText(body.message);
}

const licenseMessages: Record<string, string> = {
  pending: 'Bản cài đặt đang chờ cấp phép. Hãy liên hệ quản trị viên.',
  expired: 'Giấy phép đã hết hạn. Hãy liên hệ quản trị viên để gia hạn.',
  revoked: 'Giấy phép đã bị thu hồi. Hãy liên hệ quản trị viên.',
  unverified: 'Chưa xác minh được giấy phép. Hãy liên hệ quản trị viên.',
};

/** Thông báo cho người dùng: ưu tiên nội dung API, lỗi mạng thì nói bằng tiếng Việt. */
export function userMessage(err: unknown, fallback: string): string {
  if (axios.isAxiosError(err)) {
    if (err.code === 'ECONNABORTED' || err.code === 'ETIMEDOUT') {
      return 'Máy chủ phản hồi quá lâu. Vui lòng thử lại.';
    }
    if (!err.response) return 'Không kết nối được máy chủ. Kiểm tra mạng và thử lại.';
    const { status, data } = err.response;
    if (status === 401) return 'Phiên đăng nhập không còn hiệu lực. Vui lòng đăng nhập lại.';
    if (status === 403) return 'Bạn không có quyền thực hiện thao tác này.';
    if (status === 429) return 'Có quá nhiều yêu cầu. Vui lòng đợi một lúc rồi thử lại.';
    if (status === 503 && data && typeof data === 'object' && 'installationId' in data &&
      'status' in data && typeof data.status === 'string' && Object.prototype.hasOwnProperty.call(licenseMessages, data.status)) {
      return licenseMessages[data.status];
    }
    if (status >= 500) return 'Máy chủ đang gặp sự cố. Vui lòng thử lại sau.';
    return fromBody(data) ?? fallback;
  }
  return err instanceof Error ? vietnameseText(err.message) ?? fallback : fallback;
}
