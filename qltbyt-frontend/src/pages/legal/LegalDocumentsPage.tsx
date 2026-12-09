import { hasPermission } from '@/utils/permissions';
import { ProtectedFileLink } from '@/components/ProtectedFileLink';
import {
  Alert,
  Button,
  Card,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Select,
  Space,
  Table,
  Tag,
  Upload,
  message,
} from 'antd';
import { PlusOutlined, SearchOutlined, UploadOutlined } from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useMemo, useState } from 'react';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, DeviceListItem, PagedResult } from '@/types/api';
import type { CreateLegalDocumentPayload, LegalDocumentItem } from '@/types/phase3';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { useAuthStore } from '@/store/authStore';
import { apiUrl } from '@/utils/apiBase';
import { userMessage } from '@/utils/userMessage';
import dayjs from 'dayjs';
import customParseFormat from 'dayjs/plugin/customParseFormat';

dayjs.extend(customParseFormat);
import { requireLegalDocumentContent } from '@/utils/legalDocumentForm';

function fileUrl(path?: string) {
  if (!path) return '#';
  const normalized = path.replace(/^FILELUU[/\\]?/i, '').replace(/\\/g, '/');
  return apiUrl(`/files/${normalized}`);
}

function cell(v?: string | null) {
  const t = v?.trim();
  return t ? t : '—';
}

function permitExpiry(value?: string) {
  const raw = value?.trim();
  if (!raw) return '—';
  const dateText = /^\d{4}-\d{2}-\d{2}T/.test(raw) ? raw.slice(0, 10) : raw;
  const date = dayjs(dateText, ['DD/MM/YYYY', 'D/M/YYYY', 'YYYY-MM-DD'], true);
  if (!date.isValid()) return raw;
  const days = date.diff(dayjs().startOf('day'), 'day');
  return (
    <Space wrap size={[4, 4]}>
      <span>{date.format('DD/MM/YYYY')}</span>
      {days < 0 ? <Tag color="error">Quá hạn</Tag>
        : days <= 30 ? <Tag color="warning">{days === 0 ? 'Hết hạn hôm nay' : `Còn ${days} ngày`}</Tag> : null}
    </Space>
  );
}

export function LegalDocumentsPage() {
  const user = useAuthStore((s) => s.user);
  const staff = user?.role === 'Admin' || user?.role === 'Technician';
  const canCreate = hasPermission(user, 'legal_documents.create', staff);
  const canUpdate = hasPermission(user, 'legal_documents.update', staff);
  const canAttach = hasPermission(user, 'legal_documents.attach', staff);
  const isAdmin = hasPermission(user, 'legal_documents.delete', user?.role === 'Admin');
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<LegalDocumentItem | null>(null);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [form] = Form.useForm<CreateLegalDocumentPayload>();

  const listQuery = useQuery({
    queryKey: ['legal-documents'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<LegalDocumentItem[]>>('/api/legal-documents');
      return res.data.data ?? [];
    },
  });

  const devicesQuery = useQuery({
    queryKey: ['devices-picker-legal'],
    enabled: open,
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<PagedResult<DeviceListItem>>>(
        '/api/devices?page=1&pageSize=100&sortBy=name',
      );
      return res.data.data?.items ?? [];
    },
  });

  const deviceOptions = useMemo(
    () =>
      (devicesQuery.data ?? []).map((d) => ({
        value: String(d.id),
        label: d.deviceCode ? `${d.deviceCode} — ${d.name}` : `${d.name} (ID ${d.id})`,
      })),
    [devicesQuery.data],
  );

  const saveMutation = useMutation({
    mutationFn: async (values: CreateLegalDocumentPayload) => {
      if (editing) {
        await axiosClient.put(`/api/legal-documents/${editing.id}`, values);
      } else {
        await axiosClient.post('/api/legal-documents', values);
      }
    },
    onSuccess: () => {
      message.success('Lưu hồ sơ pháp lý thành công');
      setOpen(false);
      setEditing(null);
      form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['legal-documents'] });
    },
    onError: (err: { response?: { data?: { message?: string } } }) => {
      message.error(userMessage(err, 'Không lưu được hồ sơ pháp lý.'));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: async (id: number) => axiosClient.delete(`/api/legal-documents/${id}`),
    onSuccess: () => {
      message.success('Đã xóa hồ sơ');
      queryClient.invalidateQueries({ queryKey: ['legal-documents'] });
    },
    onError: err => message.error(userMessage(err, 'Không xóa được hồ sơ pháp lý.')),
  });

  const uploadMutation = useMutation({
    mutationFn: async ({ id, file }: { id: number; file: File }) => {
      const formData = new FormData();
      formData.append('file', file);
      await axiosClient.post(`/api/legal-documents/${id}/file`, formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
    },
    onSuccess: () => {
      message.success('Tải file thành công');
      queryClient.invalidateQueries({ queryKey: ['legal-documents'] });
    },
    onError: err => message.error(userMessage(err, 'Không tải lên được tệp hồ sơ.')),
  });

  const term = search.trim().toLocaleLowerCase('vi-VN');
  const filtered = (listQuery.data ?? []).filter(row => !term || [
    String(row.id), row.deviceDisplayName, row.deviceCode, row.deviceCodes,
    row.inspectionCertificate, row.importPermit, row.circulationPermit,
  ].some(value => value?.toLocaleLowerCase('vi-VN').includes(term)));

  return (
    <div>
      <PageHeader
        title="Hồ sơ pháp lý"
        subtitle="Tra cứu giấy tờ, hạn giấy phép và tệp của thiết bị"
        extra={
          canCreate ? (
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => {
                setEditing(null);
                form.resetFields();
                setOpen(true);
              }}
            >
              Thêm hồ sơ
            </Button>
          ) : null
        }
      />
      <Card className="app-card">
        <Input className="workflow-search" aria-label="Tìm hồ sơ pháp lý" allowClear prefix={<SearchOutlined />}
          placeholder="Tìm theo thiết bị, ID hồ sơ hoặc số giấy tờ"
          value={search} onChange={event => { setSearch(event.target.value); setPage(1); }} />
        {listQuery.isError ? (
          <Alert showIcon type="error" message={userMessage(listQuery.error, 'Không tải được danh sách hồ sơ pháp lý.')}
            action={<Button size="small" onClick={() => listQuery.refetch()}>Thử lại</Button>} />
        ) : listQuery.isLoading ? <LoadingCenter /> : (
        <Table
          rowKey="id"
          size="small"
          dataSource={filtered}
          scroll={{ x: 1600 }}
          locale={{ emptyText: term ? 'Không tìm thấy hồ sơ phù hợp' : 'Chưa có hồ sơ pháp lý' }}
          pagination={{ current: page, pageSize: 20, onChange: setPage, showTotal: (t) => `Tổng ${t} hồ sơ` }}
          columns={[
            { title: 'ID', dataIndex: 'id', width: 70 },
            {
              title: 'Thiết bị',
              width: 220,
              ellipsis: true,
              render: (_, r) => cell(r.deviceDisplayName || r.deviceCode || (r.deviceCodes !== '0' ? r.deviceCodes : undefined)),
            },
            {
              title: 'Giấy kiểm định',
              dataIndex: 'inspectionCertificate',
              width: 140,
              render: (v: string) => cell(v),
            },
            {
              title: 'Giấy nhập khẩu',
              dataIndex: 'importPermit',
              width: 140,
              render: (v: string) => cell(v),
            },
            {
              title: 'Hạn nhập khẩu',
              dataIndex: 'importPermitExpiry',
              width: 155,
              render: permitExpiry,
            },
            {
              title: 'GP lưu hành',
              dataIndex: 'circulationPermit',
              width: 120,
              render: (v: string) => cell(v),
            },
            {
              title: 'Hạn lưu hành',
              dataIndex: 'circulationPermitExpiry',
              width: 155,
              render: permitExpiry,
            },
            {
              title: 'Gói thầu',
              dataIndex: 'biddingInfo',
              width: 140,
              ellipsis: true,
              render: (v: string) => cell(v),
            },
            {
              title: 'Giá VAT',
              dataIndex: 'priceWithVat',
              width: 120,
              render: (v) => (v != null ? Number(v).toLocaleString('vi-VN') : '—'),
            },
            {
              title: 'Tệp',
              dataIndex: 'filePath',
              width: 80,
              render: (p) =>
                p ? (
                  <ProtectedFileLink href={fileUrl(p)}>
                    Mở tệp
                  </ProtectedFileLink>
                ) : (
                  '—'
                ),
            },
            ...(canUpdate || canAttach || isAdmin
              ? [
                  {
                    title: '',
                    width: 220,
                    fixed: 'right' as const,
                    render: (_: unknown, r: LegalDocumentItem) => (
                      <Space>
                        <Upload
                          disabled={!canAttach}
                          showUploadList={false}
                          beforeUpload={(file) => {
                            uploadMutation.mutate({ id: r.id, file });
                            return false;
                          }}
                        >
                          <Button disabled={!canAttach} size="small" icon={<UploadOutlined />}>
                            Tải tệp lên
                          </Button>
                        </Upload>
                        <Button
                          disabled={!canUpdate}
                          size="small"
                          onClick={() => {
                            setEditing(r);
                            form.setFieldsValue({
                              inspectionCertificate: r.inspectionCertificate,
                              importPermit: r.importPermit,
                              importPermitExpiry: r.importPermitExpiry,
                              circulationPermit: r.circulationPermit,
                              circulationPermitExpiry: r.circulationPermitExpiry,
                              certificateOfOrigin: r.certificateOfOrigin,
                              qualityCertificate: r.qualityCertificate,
                              manufactureYear: r.manufactureYear,
                              customsDeclaration: r.customsDeclaration,
                              packingList: r.packingList,
                              billOfLading: r.billOfLading,
                              importInvoice: r.importInvoice,
                              salesInvoice: r.salesInvoice,
                              biddingInfo: r.biddingInfo,
                              priceWithVat: r.priceWithVat,
                              priceWithoutVat: r.priceWithoutVat,
                              depreciationInfo: r.depreciationInfo,
                              fundingSource: r.fundingSource,
                              deviceCodes:
                                r.deviceCodes && r.deviceCodes !== '0' ? r.deviceCodes : undefined,
                            });
                            setOpen(true);
                          }}
                        >
                          Sửa
                        </Button>
                        {isAdmin && (
                          <Popconfirm title="Xóa hồ sơ?" onConfirm={() => deleteMutation.mutate(r.id)}>
                            <Button size="small" danger>
                              Xóa
                            </Button>
                          </Popconfirm>
                        )}
                      </Space>
                    ),
                  },
                ]
              : []),
          ]}
        />)}
      </Card>
      <Modal
        open={open}
        title={editing ? 'Cập nhật hồ sơ' : 'Thêm hồ sơ pháp lý'}
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saveMutation.isPending}
        onCancel={() => {
          setOpen(false);
          setEditing(null);
          form.resetFields();
        }}
        onOk={() => form.submit()}
        width={720}
        destroyOnClose
      >
        <Form form={form} layout="vertical" onFinish={(v) => saveMutation.mutate(v)}>
          <Form.Item
            name="deviceCodes"
            label="Thiết bị"
            tooltip="Hệ cũ lưu ID thiết bị vào cột MaThietbi (không phải mã MaTB)."
            dependencies={[
              'inspectionCertificate',
              'importPermit',
              'importPermitExpiry',
              'circulationPermit',
              'circulationPermitExpiry',
              'biddingInfo',
              'priceWithVat',
              'priceWithoutVat',
              'fundingSource',
              'depreciationInfo',
            ]}
            rules={[requireLegalDocumentContent]}
          >
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn thiết bị"
              options={deviceOptions}
              loading={devicesQuery.isLoading}
            />
          </Form.Item>
          <Form.Item name="inspectionCertificate" label="Mã giấy kiểm định chất lượng">
            <Input />
          </Form.Item>
          <Form.Item name="importPermit" label="Mã giấy phép nhập khẩu">
            <Input />
          </Form.Item>
          <Form.Item name="importPermitExpiry" label="Thời hạn giấy phép nhập khẩu">
            <Input placeholder="dd/MM/yyyy hoặc text" />
          </Form.Item>
          <Form.Item name="circulationPermit" label="Mã giấy phép lưu hành">
            <Input />
          </Form.Item>
          <Form.Item name="circulationPermitExpiry" label="Thời hạn giấy phép lưu hành">
            <Input />
          </Form.Item>
          <Form.Item name="biddingInfo" label="Thông tin gói thầu">
            <Input.TextArea rows={2} />
          </Form.Item>
          <Form.Item name="priceWithVat" label="Giá có VAT (VND)">
            <InputNumber style={{ width: '100%' }} min={0} />
          </Form.Item>
          <Form.Item name="priceWithoutVat" label="Giá trừ VAT (VND)">
            <InputNumber style={{ width: '100%' }} min={0} />
          </Form.Item>
          <Form.Item name="fundingSource" label="Nguồn vốn">
            <Input />
          </Form.Item>
          <Form.Item name="depreciationInfo" label="Thông tin khấu hao">
            <Input />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
