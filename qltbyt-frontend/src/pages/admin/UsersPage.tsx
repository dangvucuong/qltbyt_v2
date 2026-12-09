import { Button, Card, Form, Input, Modal, Popconfirm, Select, Space, Table, message } from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import axiosClient, { refreshSessionPermissions } from '@/api/axiosClient';
import { getRoles, rolesKey } from '@/api/rolesApi';
import type { ApiResponse, OrganizationItem } from '@/types/api';
import type { CreateUserPayload, UpdateUserPayload, UserAccountItem } from '@/types/phase2';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { ACCOUNT_TYPE_OPTIONS } from '@/utils/permissions';
import { formatMaDv, parseMaDvToIds, toOrgSelectOptions } from '@/utils/organizationOptions';

function accountTypeLabel(value?: number | string | null): string {
  if (value === undefined || value === null || value === '') return '—';
  const n = Number(value);
  return ACCOUNT_TYPE_OPTIONS.find((t) => t.value === n)?.label ?? String(value);
}

type UserFormValues = {
  username?: string;
  password?: string;
  fullName?: string;
  phone?: string;
  email?: string;
  accountType?: number;
  roleId?: number;
  organizationIdList?: number[];
  signingUserId?: string;
  signingSerialNumber?: string;
  newPassword?: string;
};

export function UsersPage() {
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<UserAccountItem | null>(null);
  const [form] = Form.useForm<UserFormValues>();
  const rolesQuery = useQuery({ queryKey: rolesKey, queryFn: getRoles });

  const usersQuery = useQuery({
    queryKey: ['users'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<UserAccountItem[]>>('/api/users');
      return res.data.data ?? [];
    },
  });

  const orgsQuery = useQuery({
    queryKey: ['organizations'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<OrganizationItem[]>>('/api/organizations');
      return res.data.data ?? [];
    },
  });

  const orgOptions = toOrgSelectOptions(orgsQuery.data);

  const saveMutation = useMutation({
    mutationFn: async (values: UserFormValues) => {
      const organizationIds = formatMaDv(values.organizationIdList);
      if (editing) {
        const payload: UpdateUserPayload = {
          fullName: values.fullName,
          phone: values.phone,
          email: values.email,
          accountType: values.accountType,
          roleId: values.roleId,
          organizationIds,
          signingUserId: values.signingUserId?.trim() ?? '',
          signingSerialNumber: values.signingSerialNumber?.trim() ?? '',
          newPassword: values.newPassword?.trim() || undefined,
        };
        // POST thay PUT: IIS/WebDAV trên server hay chặn PUT (405)
        await axiosClient.post(`/api/users/${editing.id}/update`, payload);
      } else {
        const payload: CreateUserPayload = {
          username: values.username!,
          password: values.password!,
          fullName: values.fullName,
          phone: values.phone,
          email: values.email,
          accountType: values.accountType!,
          roleId: values.roleId,
          organizationIds,
          signingUserId: values.signingUserId?.trim() ?? '',
          signingSerialNumber: values.signingSerialNumber?.trim() ?? '',
        };
        await axiosClient.post('/api/users', payload);
      }
    },
    onSuccess: () => {
      message.success('Lưu tài khoản thành công');
      setOpen(false);
      setEditing(null);
      form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['users'] });
      void queryClient.invalidateQueries({ queryKey: rolesKey });
      void refreshSessionPermissions().catch(() => undefined);
    },
    onError: (e: unknown) => {
      const err = e as {
        response?: {
          status?: number;
          data?: { message?: string; Message?: string; errors?: string[]; Errors?: string[] };
        };
      };
      const data = err.response?.data;
      const detail =
        data?.message ||
        data?.Message ||
        data?.errors?.[0] ||
        data?.Errors?.[0];
      if (err.response?.status === 403) {
        message.error('Không có quyền sửa tài khoản (cần quyền Admin).');
        return;
      }
      if (err.response?.status === 405) {
        message.error(
          'Server chặn PUT/POST (405). Cập nhật web.config API (tắt WebDAV) rồi recycle App Pool.',
        );
        return;
      }
      message.error(detail || 'Lưu thất bại');
    },
  });

  const deleteMutation = useMutation({
    mutationFn: async (id: number) => axiosClient.post(`/api/users/${id}/delete`),
    onSuccess: () => {
      message.success('Đã xóa tài khoản');
      queryClient.invalidateQueries({ queryKey: ['users'] });
    },
    onError: () => message.error('Xóa thất bại'),
  });

  if (usersQuery.isLoading) return <LoadingCenter />;

  return (
    <div>
      <PageHeader
        title="Tài khoản"
        subtitle="Quản lý đăng nhập và phân quyền"
        extra={
          <Button
            type="primary"
            icon={<PlusOutlined />}
            onClick={() => {
              setEditing(null);
              form.resetFields();
              setOpen(true);
            }}
          >
            Thêm tài khoản
          </Button>
        }
      />
      <Card className="app-card">
        <Table
          rowKey="id"
          dataSource={usersQuery.data ?? []}
          columns={[
            { title: 'Đăng nhập', dataIndex: 'username' },
            { title: 'Họ tên', dataIndex: 'fullName' },
            { title: 'Email', dataIndex: 'email' },
            { title: 'Loại TK', dataIndex: 'accountType', render: (v) => accountTypeLabel(v) },
            { title: 'Vai trò', dataIndex: 'roleName', render: (name) => name || 'Chưa gán' },
            {
              title: 'Khoa/phòng',
              dataIndex: 'organizationIds',
              ellipsis: true,
              render: (raw: string | undefined) => {
                const ids = parseMaDvToIds(raw);
                if (!ids.length) return '—';
                const names = ids.map((id) => orgOptions.find((o) => o.value === id)?.label ?? `#${id}`);
                return names.join(', ');
              },
            },
            {
              title: '',
              render: (_, r) => (
                <Space>
                  <Button
                    size="small"
                    onClick={() => {
                      setEditing(r);
                      form.setFieldsValue({
                        fullName: r.fullName,
                        phone: r.phone,
                        email: r.email,
                        accountType:
                          r.accountType === undefined || r.accountType === null
                            ? undefined
                            : Number(r.accountType),
                        roleId: r.roleId ?? undefined,
                        organizationIdList: parseMaDvToIds(r.organizationIds),
                        signingUserId: r.signingUserId ?? '',
                        signingSerialNumber: r.signingSerialNumber ?? '',
                        newPassword: undefined,
                      });
                      setOpen(true);
                    }}
                  >
                    Sửa
                  </Button>
                  <Popconfirm title="Xóa tài khoản?" onConfirm={() => deleteMutation.mutate(r.id)}>
                    <Button size="small" danger>Xóa</Button>
                  </Popconfirm>
                </Space>
              ),
            },
          ]}
        />
      </Card>
      <Modal
        title={editing ? 'Sửa tài khoản' : 'Thêm tài khoản'}
        open={open}
        onCancel={() => setOpen(false)}
        onOk={() => form.submit()}
        confirmLoading={saveMutation.isPending}
        destroyOnClose
      >
        <Form form={form} layout="vertical" onFinish={(v) => saveMutation.mutate(v)}>
          {!editing && (
            <>
              <Form.Item name="username" label="Tên đăng nhập" rules={[{ required: true }]}>
                <Input />
              </Form.Item>
              <Form.Item
                name="password"
                label="Mật khẩu"
                rules={[
                  { required: true, message: 'Nhập mật khẩu' },
                  { min: 6, message: 'Mật khẩu phải có ít nhất 6 ký tự' },
                ]}
              >
                <Input.Password />
              </Form.Item>
            </>
          )}
          <Form.Item name="fullName" label="Họ tên">
            <Input />
          </Form.Item>
          <Form.Item name="email" label="Email">
            <Input />
          </Form.Item>
          <Form.Item name="phone" label="Điện thoại">
            <Input />
          </Form.Item>
          <Form.Item name="signingUserId" label="User ID CA2 RS" extra="Nhập cùng serial chứng thư. Xóa cả hai để bỏ cấu hình ký.">
            <Input maxLength={128} autoComplete="off" />
          </Form.Item>
          <Form.Item name="signingSerialNumber" label="Serial number chứng thư">
            <Input maxLength={256} autoComplete="off" />
          </Form.Item>
          <Form.Item name="roleId" label="Vai trò" rules={[{ required: true, message: 'Chọn vai trò cho tài khoản.' }]}>
            <Select loading={rolesQuery.isLoading} disabled={rolesQuery.isError} placeholder="Chọn vai trò"
              options={(rolesQuery.data ?? []).filter((role) => role.isActive)
                .map((role) => ({ value: role.id, label: role.name }))} />
          </Form.Item>
          <Form.Item name="accountType" label="Loại tài khoản (tương thích)" rules={[{ required: true }]}>
            <Select
              options={ACCOUNT_TYPE_OPTIONS.map((t) => ({ value: t.value, label: t.label }))}
              optionFilterProp="label"
            />
          </Form.Item>
          <Form.Item name="organizationIdList" label="Khoa/phòng (đơn vị)">
            <Select
              mode="multiple"
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn khoa/phòng"
              options={orgOptions}
              loading={orgsQuery.isLoading}
            />
          </Form.Item>
          {editing && (
            <Form.Item
              name="newPassword"
              label="Mật khẩu mới"
              rules={[
                {
                  validator: async (_, value) => {
                    const v = typeof value === 'string' ? value.trim() : '';
                    if (!v) return;
                    if (v.length < 6) {
                      throw new Error('Mật khẩu mới phải có ít nhất 6 ký tự');
                    }
                  },
                },
              ]}
            >
              <Input.Password placeholder="Để trống nếu không đổi" />
            </Form.Item>
          )}
        </Form>
      </Modal>
    </div>
  );
}
