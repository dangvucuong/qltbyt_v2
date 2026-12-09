import { useAuthStore } from '@/store/authStore';
import { hasPermission } from '@/utils/permissions';
import { Button, Card, Form, Input, Modal, Popconfirm, Select, Space, Table, message } from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, OrganizationItem } from '@/types/api';
import type { PersonnelItem } from '@/types/phase2';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { QueryFailure } from '@/components/QueryFailure';
import { userMessage } from '@/utils/userMessage';
import { toOrgSelectOptions } from '@/utils/organizationOptions';

export function PersonnelPage() {
  const user = useAuthStore((state) => state.user);
  const can = (action: string) => hasPermission(user, `personnel.${action}`, true);
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<PersonnelItem | null>(null);
  const [form] = Form.useForm();

  const listQuery = useQuery({
    queryKey: ['personnel'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<PersonnelItem[]>>('/api/personnel');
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

  const saveMutation = useMutation({
    mutationFn: async (values: Partial<PersonnelItem>) => {
      const payload = {
        ...values,
        organizationId: values.organizationId ?? null,
      };
      if (editing) {
        await axiosClient.put(`/api/personnel/${editing.id}`, payload);
      } else {
        await axiosClient.post('/api/personnel', payload);
      }
    },
    onSuccess: () => {
      message.success('Lưu nhân sự thành công');
      setOpen(false);
      setEditing(null);
      form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['personnel'] });
    },
    onError: err => message.error(userMessage(err, 'Không lưu được nhân sự.')),
  });

  const deleteMutation = useMutation({
    mutationFn: async (id: number) => axiosClient.delete(`/api/personnel/${id}`),
    onSuccess: () => {
      message.success('Đã xóa');
      queryClient.invalidateQueries({ queryKey: ['personnel'] });
    },
    onError: err => message.error(userMessage(err, 'Không xóa được nhân sự.')),
  });

  if (listQuery.isLoading) return <LoadingCenter />;

  return (
    <div>
      <PageHeader
        title="Nhân sự"
        subtitle="Quản lý nhân sự theo đơn vị"
        extra={
          <Button
            disabled={!can('create')}
            type="primary"
            icon={<PlusOutlined />}
            onClick={() => {
              setEditing(null);
              form.resetFields();
              setOpen(true);
            }}
          >
            Thêm nhân sự
          </Button>
        }
      />
      <Card className="app-card">
        {listQuery.isError ? <QueryFailure error={listQuery.error} fallback="Không tải được danh sách nhân sự."
          onRetry={() => listQuery.refetch()} loading={listQuery.isFetching} /> : (
        <Table
          rowKey="id"
          dataSource={listQuery.data ?? []}
          columns={[
            { title: 'Họ tên', dataIndex: 'fullName' },
            { title: 'Đơn vị', dataIndex: 'organizationName' },
            { title: 'Điện thoại', dataIndex: 'phone' },
            { title: 'Email', dataIndex: 'email' },
            {
              title: '',
              render: (_, r) => (
                <Space>
                  <Button
                    disabled={!can('update')}
                    size="small"
                    onClick={() => {
                      setEditing(r);
                      form.setFieldsValue(r);
                      setOpen(true);
                    }}
                  >
                    Sửa
                  </Button>
                  <Popconfirm disabled={!can('delete')} title="Xóa?" onConfirm={() => deleteMutation.mutate(r.id)}>
                    <Button disabled={!can('delete')} size="small" danger>Xóa</Button>
                  </Popconfirm>
                </Space>
              ),
            },
          ]}
        />)}
      </Card>
      <Modal
        title={editing ? 'Sửa nhân sự' : 'Thêm nhân sự'}
        open={open}
        onCancel={() => setOpen(false)}
        onOk={() => form.submit()}
        confirmLoading={saveMutation.isPending}
        destroyOnClose
      >
        <Form form={form} layout="vertical" onFinish={(v) => saveMutation.mutate(v)}>
          <Form.Item name="fullName" label="Họ tên" rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="identityNumber" label="CMND/CCCD">
            <Input />
          </Form.Item>
          <Form.Item name="organizationId" label="Đơn vị">
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn khoa/phòng"
              options={toOrgSelectOptions(orgsQuery.data)}
            />
          </Form.Item>
          <Form.Item name="phone" label="Điện thoại">
            <Input />
          </Form.Item>
          <Form.Item
            name="email"
            label="Email"
            rules={[{ type: 'email', message: 'Email không đúng định dạng' }]}
          >
            <Input />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
