import { Button, Card, List, Tag, Typography, message } from 'antd';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dayjs from 'dayjs';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';
import type { NotificationItem } from '@/types/events';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { useAuthStore } from '@/store/authStore';
import { hasPermission } from '@/utils/permissions';

export function NotificationsPage() {
  const canMarkRead = useAuthStore((state) => hasPermission(state.user, 'notifications.mark_read', true));
  const queryClient = useQueryClient();
  const q = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<NotificationItem[]>>('/api/notifications');
      return res.data.data ?? [];
    },
  });

  const markRead = useMutation({
    mutationFn: async (id: number) => {
      await axiosClient.put(`/api/notifications/${id}/read`);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllRead = useMutation({
    mutationFn: async () => {
      await axiosClient.put('/api/notifications/read-all');
    },
    onSuccess: () => {
      message.success('Đã đánh dấu tất cả là đã đọc');
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    },
    onError: () => message.error('Thao tác thất bại'),
  });

  const unreadCount = (q.data ?? []).filter((n) => !n.isRead).length;

  if (q.isLoading) return <LoadingCenter />;

  return (
    <div>
      <PageHeader
        title="Thông báo"
        subtitle="Danh sách cảnh báo và tin nội bộ"
        extra={
          canMarkRead && unreadCount > 0 ? (
            <Button
              type="primary"
              loading={markAllRead.isPending}
              onClick={() => markAllRead.mutate()}
            >
              Đánh dấu đã đọc tất cả ({unreadCount})
            </Button>
          ) : null
        }
      />
      <Card className="app-card">
        <List
          dataSource={q.data ?? []}
          locale={{ emptyText: 'Không có thông báo' }}
          renderItem={(item) => (
            <List.Item
              style={{
                background: item.isRead ? undefined : '#e6f4ff',
                borderLeft: item.isRead ? '3px solid transparent' : '3px solid #1677ff',
                paddingInline: 12,
              }}
              actions={
                canMarkRead && !item.isRead
                  ? [
                      <Button type="link" size="small" onClick={() => markRead.mutate(item.id)}>
                        Đánh dấu đã đọc
                      </Button>,
                    ]
                  : undefined
              }
            >
              <List.Item.Meta
                title={
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                    <Typography.Text strong={!item.isRead}>{item.title}</Typography.Text>
                    <Tag color={item.isRead ? 'default' : 'blue'}>
                      {item.isRead ? 'Đã xem' : 'Chưa xem'}
                    </Tag>
                  </span>
                }
                description={
                  <>
                    <div>{item.content}</div>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {item.createdAt ? dayjs(item.createdAt).format('DD/MM/YYYY HH:mm') : ''}
                    </Typography.Text>
                  </>
                }
              />
            </List.Item>
          )}
        />
      </Card>
    </div>
  );
}
