import { Badge, Button, Dropdown, Tag, Tooltip, Typography, message } from 'antd';
import { useAuthStore } from '@/store/authStore';
import { hasPermission } from '@/utils/permissions';
import { BellOutlined } from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dayjs from 'dayjs';
import { useNavigate } from 'react-router-dom';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';
import type { NotificationItem } from '@/types/events';

function formatTime(value?: string) {
  return value ? dayjs(value).format('DD/MM/YYYY HH:mm') : '';
}

export function NotificationBell() {
  const canMarkRead = useAuthStore((state) => hasPermission(state.user, 'notifications.mark_read', true));
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const q = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<NotificationItem[]>>('/api/notifications');
      return res.data.data ?? [];
    },
    refetchInterval: 60_000,
  });

  const items = q.data ?? [];
  const unreadItems = items.filter((item) => !item.isRead);
  const readItems = items.filter((item) => item.isRead);

  const markRead = useMutation({
    mutationFn: async (id: number) => {
      await axiosClient.put(`/api/notifications/${id}/read`);
    },
    onMutate: async (id) => {
      await queryClient.cancelQueries({ queryKey: ['notifications'] });
      const previous = queryClient.getQueryData<NotificationItem[]>(['notifications']);
      queryClient.setQueryData<NotificationItem[]>(['notifications'], (current) =>
        (current ?? []).map((item) => (item.id === id ? { ...item, isRead: true } : item)),
      );
      return { previous };
    },
    onError: (_error, _id, context) => {
      if (context?.previous) {
        queryClient.setQueryData(['notifications'], context.previous);
      }
      message.error('Không đánh dấu được đã xem');
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllRead = useMutation({
    mutationFn: async () => {
      await axiosClient.put('/api/notifications/read-all');
    },
    onMutate: async () => {
      await queryClient.cancelQueries({ queryKey: ['notifications'] });
      const previous = queryClient.getQueryData<NotificationItem[]>(['notifications']);
      queryClient.setQueryData<NotificationItem[]>(['notifications'], (current) =>
        (current ?? []).map((item) => ({ ...item, isRead: true })),
      );
      return { previous };
    },
    onError: (_error, _vars, context) => {
      if (context?.previous) {
        queryClient.setQueryData(['notifications'], context.previous);
      }
      message.error('Không tắt được thông báo chưa xem');
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const viewAll = async () => {
    try {
      if (canMarkRead && unreadItems.length > 0) {
        await markAllRead.mutateAsync();
      }
      navigate('/notifications');
    } catch {
      // Lỗi đã được báo trong mutation.
    }
  };

  const renderItem = (item: NotificationItem) => (
    <button
      key={item.id}
      type="button"
      onClick={() => {
        if (canMarkRead && !item.isRead) markRead.mutate(item.id);
      }}
      style={{
        display: 'block',
        width: '100%',
        textAlign: 'left',
        border: 'none',
        borderBottom: '1px solid #f0f0f0',
        borderLeft: item.isRead ? '3px solid transparent' : '3px solid #1677ff',
        background: item.isRead ? '#fff' : '#e6f4ff',
        padding: '8px 12px',
        cursor: item.isRead ? 'default' : 'pointer',
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
        <Typography.Text strong={!item.isRead} ellipsis style={{ flex: 1 }}>
          {item.title || 'Thông báo'}
        </Typography.Text>
        <Tag color={item.isRead ? 'default' : 'blue'} style={{ marginInlineEnd: 0 }}>
          {item.isRead ? 'Đã xem' : 'Chưa xem'}
        </Tag>
      </div>
      {item.content && (
        <Typography.Paragraph
          type={item.isRead ? 'secondary' : undefined}
          ellipsis={{ rows: 2 }}
          style={{ margin: '4px 0 0', fontSize: 13 }}
        >
          {item.content}
        </Typography.Paragraph>
      )}
      <Typography.Text type="secondary" style={{ fontSize: 11 }}>
        {formatTime(item.createdAt)}
      </Typography.Text>
    </button>
  );

  const renderSection = (title: string, sectionItems: NotificationItem[], emptyText: string) => (
    <div>
      <div style={{ padding: '6px 12px', background: '#fafafa', fontSize: 12, fontWeight: 600 }}>
        {title} ({sectionItems.length})
      </div>
      {sectionItems.length === 0 ? (
        <div style={{ padding: '10px 12px', color: '#8c8c8c', fontSize: 13 }}>{emptyText}</div>
      ) : (
        sectionItems.map(renderItem)
      )}
    </div>
  );

  const panel = (
    <div
      style={{
        width: 360,
        background: '#fff',
        borderRadius: 8,
        boxShadow: '0 6px 16px rgba(0,0,0,0.12)',
        overflow: 'hidden',
      }}
    >
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          padding: '8px 12px',
          borderBottom: '1px solid #f0f0f0',
        }}
      >
        <Typography.Text strong>Thông báo</Typography.Text>
        <Tooltip title="Đánh dấu tất cả đã xem và mở danh sách. Badge sẽ tắt.">
          <Button type="link" size="small" loading={markAllRead.isPending} onClick={viewAll}>
            Xem tất cả
          </Button>
        </Tooltip>
      </div>
      <div style={{ maxHeight: 380, overflow: 'auto' }}>
        {items.length === 0 ? (
          <div style={{ padding: 16, color: '#8c8c8c' }}>Không có thông báo</div>
        ) : (
          <>
            {renderSection('Chưa xem', unreadItems, 'Không còn thông báo chưa xem')}
            {renderSection('Đã xem', readItems, 'Chưa có thông báo đã xem')}
          </>
        )}
      </div>
    </div>
  );

  return (
    <Dropdown dropdownRender={() => panel} trigger={['click']} placement="bottomRight">
      <Badge count={unreadItems.length} size="small">
        <Button type="text" icon={<BellOutlined />} aria-label="Thông báo" />
      </Badge>
    </Dropdown>
  );
}
