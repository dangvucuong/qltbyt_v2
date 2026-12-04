import { Alert, Button, Card, Form, Input, Space, message } from 'antd';
import { useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';
import { PageHeader } from '@/components/PageHeader';
import { userMessage } from '@/utils/userMessage';
import { useAuthStore } from '@/store/authStore';

type SigningProfile = { signingUserId: string | null; signingSerialNumber: string | null };
const signingPath = '/api/auth/me/signing-profile';

export function ProfilePage() {
  const [form] = Form.useForm();
  const [signingForm] = Form.useForm<SigningProfile>();
  const userId = useAuthStore((state) => state.user?.id);
  const queryClient = useQueryClient();
  const signingKey = ['my-signing-profile', userId];
  const signingQuery = useQuery({
    queryKey: signingKey,
    queryFn: async ({ signal }) => {
      const { data } = await axiosClient.get<ApiResponse<SigningProfile>>(signingPath, { signal });
      if (!data.data) throw new Error('Không đọc được thông tin ký số.');
      return data.data;
    },
    refetchOnWindowFocus: false,
  });
  useEffect(() => {
    if (signingQuery.data) signingForm.setFieldsValue(signingQuery.data);
  }, [signingForm, signingQuery.data]);

  const saveSigning = useMutation({
    mutationFn: async (values: SigningProfile) => {
      const { data } = await axiosClient.post<ApiResponse<SigningProfile>>(signingPath, {
        signingUserId: values.signingUserId?.trim() || null,
        signingSerialNumber: values.signingSerialNumber?.trim() || null,
      });
      if (!data.data) throw new Error('Không lưu được thông tin ký số.');
      return data.data;
    },
    onSuccess: (saved) => {
      queryClient.setQueryData(signingKey, saved);
      signingForm.setFieldsValue(saved);
      message.success('Đã lưu thông tin ký số.');
    },
    onError: (error) => message.error(userMessage(error, 'Không lưu được thông tin ký số.')),
  });

  const onFinish = async (values: { currentPassword: string; newPassword: string }) => {
    try {
      await axiosClient.post<ApiResponse<object>>('/api/auth/change-password', values);
      message.success('Đổi mật khẩu thành công');
      form.resetFields();
    } catch (e: unknown) {
      const err = e as { response?: { data?: { message?: string } } };
      message.error(err.response?.data?.message ?? 'Đổi mật khẩu thất bại');
    }
  };

  return (
    <div>
      <PageHeader title="Tài khoản" />
      <Space direction="vertical" size="middle" style={{ display: 'flex', maxWidth: 480 }}>
      <Card className="app-card" title="Đổi mật khẩu">
        <Form form={form} layout="vertical" onFinish={onFinish}>
          <Form.Item name="currentPassword" label="Mật khẩu hiện tại" rules={[{ required: true }]}>
            <Input.Password />
          </Form.Item>
          <Form.Item name="newPassword" label="Mật khẩu mới" rules={[{ required: true, min: 6 }]}>
            <Input.Password />
          </Form.Item>
          <Button type="primary" htmlType="submit">Lưu mật khẩu</Button>
        </Form>
      </Card>
      <Card className="app-card" title="Thông tin ký số" loading={signingQuery.isPending}>
        {signingQuery.isError ? (
          <Alert type="error" showIcon
            message={userMessage(signingQuery.error, 'Không tải được thông tin ký số.')}
            action={<Button size="small" onClick={() => void signingQuery.refetch()}>Tải lại</Button>} />
        ) : (
          <Form form={signingForm} layout="vertical" onFinish={(values) => saveSigning.mutate(values)}>
            <Form.Item name="signingUserId" label="User ID CA2 RS"
              extra="Nhập cả hai trường để cấu hình ký. Xóa cả hai trường rồi lưu để gỡ cấu hình.">
              <Input maxLength={128} autoComplete="off" />
            </Form.Item>
            <Form.Item name="signingSerialNumber" label="Serial number chứng thư">
              <Input maxLength={256} autoComplete="off" />
            </Form.Item>
            <Button type="primary" htmlType="submit" loading={saveSigning.isPending}>Lưu thông tin ký số</Button>
          </Form>
        )}
      </Card>
      </Space>
    </div>
  );
}
