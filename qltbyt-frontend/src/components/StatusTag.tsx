import { Tag } from 'antd';
import type { ReactNode } from 'react';
import { statusTone, type StatusTone } from '@/theme/statusTone';

export function StatusTag({ label, tone, children, className }: {
  label?: string;
  tone?: StatusTone;
  children?: ReactNode;
  className?: string;
}) {
  return (
    <Tag className={`app-status-tag${className ? ` ${className}` : ''}`}
      data-tone={tone ?? statusTone(label)}>
      {children ?? (label || 'Chưa ghi nhận')}
    </Tag>
  );
}
