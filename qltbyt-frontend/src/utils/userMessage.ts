import axios from 'axios';

type ApiErrorBody = {
  message?: string;
  errors?: string[];
};

/** Câu lỗi của axios/thư viện, không đưa nguyên văn ra giao diện. */
const LIBRARY_MESSAGE =
  /^(Network Error|Request failed with status code \d+|timeout of \d+ms exceeded|canceled)$/i;

function fromBody(data: unknown): string | null {
  if (!data || typeof data !== 'object') return null;
  const body = data as ApiErrorBody;
  const details = body.errors?.map((item) => item?.trim()).filter((item): item is string => Boolean(item));
  if (details?.length) return details.join('; ');
  if (body.message?.trim()) return body.message.trim();
  return null;
}

/** Thông báo cho người dùng: ưu tiên nội dung API, lỗi mạng thì nói bằng tiếng Việt. */
export function userMessage(err: unknown, fallback: string): string {
  if (axios.isAxiosError(err)) {
    if (!err.response) return 'Không kết nối được máy chủ. Kiểm tra mạng và thử lại.';
    return fromBody(err.response.data) ?? fallback;
  }
  if (err instanceof Error) {
    const text = err.message.trim();
    if (text && !LIBRARY_MESSAGE.test(text) && !text.startsWith('The ')) return text;
  }
  return fallback;
}
