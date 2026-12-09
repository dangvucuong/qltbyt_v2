import { Button, message } from 'antd';
import type { ReactNode } from 'react';
import axiosClient from '@/api/axiosClient';
import { useAuthStore } from '@/store/authStore';

export function ProtectedFileLink({ href, children, title }: {
  href?: string;
  children: ReactNode;
  title?: string;
}) {
  const protectedMode = useAuthStore((state) => state.user?.permissionModeEnabled);
  if (!href) return null;
  if (!protectedMode) return <a href={href} title={title} target="_blank" rel="noreferrer">{children}</a>;

  const download = async () => {
    try {
      const path = new URL(href, window.location.origin).pathname;
      if (!/^\/(files|captures|hdbaotri)\//i.test(path)) return;
      const { data } = await axiosClient.get<Blob>(path, { responseType: 'blob' });
      const url = URL.createObjectURL(data);
      const link = document.createElement('a');
      link.href = url;
      link.download = decodeURIComponent(path.split('/').pop() || 'tai-lieu');
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    } catch {
      message.error('Không tải được tệp. Hãy kiểm tra quyền hoặc thử lại.');
    }
  };
  return <Button type="link" title={title} style={{ padding: 0 }} onClick={() => void download()}>{children}</Button>;
}
