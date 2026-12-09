import { Alert, Button, Card, Input, Select, Space, Table, Tooltip, Upload, message } from 'antd';
import { PlusOutlined, QrcodeOutlined, SearchOutlined, UploadOutlined } from '@ant-design/icons';
import { useMutation, useQuery } from '@tanstack/react-query';
import { isAxiosError } from 'axios';
import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import dayjs from 'dayjs';
import axiosClient from '@/api/axiosClient';
import type {
  ApiResponse,
  DeviceListItem,
  MasterItem,
  OrganizationItem,
  PagedResult,
} from '@/types/api';
import type { BiddingPackageItem } from '@/types/phase3';
import { PageHeader } from '@/components/PageHeader';
import { StatusTag } from '@/components/StatusTag';
import { useAuthStore } from '@/store/authStore';
import { toOrgSelectOptions } from '@/utils/organizationOptions';
import { userMessage } from '@/utils/userMessage';
import { hasPermission, canAccessBidding } from '@/utils/permissions';
import { ExcelImportReportModal, type ExcelImportReport } from '@/components/ExcelImportReportModal';

export function DeviceListPage() {
  const [importReport, setImportReport] = useState<ExcelImportReport | null>(null);
  const [params, setParams] = useSearchParams();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const role = user?.role;
  const canBrowseBidding = canAccessBidding(user);
  const canImport = hasPermission(user, 'devices.import', role === 'Admin' || role === 'Technician');
  const canCreate = hasPermission(user, 'devices.create', role === 'Admin' || role === 'Technician');
  const page = Number(params.get('page') || 1);
  const pageSizeRaw = Number(params.get('pageSize') || 20);
  const pageSize = [10, 20, 50, 100].includes(pageSizeRaw) ? pageSizeRaw : 20;
  const search = params.get('search') || '';
  const organizationId = params.get('organizationId');
  const statusId = params.get('statusId');
  const typeId = params.get('typeId');
  const biddingPackageCode = params.get('biddingPackageCode') || '';
  const days = Number(params.get('expiringWithinDays'));
  const inspectionDays = [30, 60, 90].includes(days) ? days : undefined;

  const devicesQuery = useQuery({
    queryKey: ['devices', page, pageSize, search, organizationId, statusId, typeId, biddingPackageCode, inspectionDays],
    queryFn: async () => {
      const q = new URLSearchParams({
        page: String(page),
        pageSize: String(pageSize),
      });
      if (search) q.set('search', search);
      if (organizationId) q.set('organizationId', organizationId);
      if (statusId) q.set('statusId', statusId);
      if (typeId) q.set('typeId', typeId);
      if (biddingPackageCode) q.set('biddingPackageCode', biddingPackageCode);
      if (inspectionDays) {
        q.set('expiringWithinDays', String(inspectionDays));
        q.set('sortBy', 'inspection');
      }
      const res = await axiosClient.get<ApiResponse<PagedResult<DeviceListItem>>>(
        `/api/devices?${q}`,
      );
      return res.data.data!;
    },
  });

  const masterTypes = useQuery({
    queryKey: ['master', 'device-types'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<MasterItem[]>>('/api/master/device-types');
      return res.data.data ?? [];
    },
  });

  const masterStatus = useQuery({
    queryKey: ['master', 'status'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<MasterItem[]>>('/api/master/status');
      return res.data.data ?? [];
    },
  });

  const orgs = useQuery({
    queryKey: ['organizations'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<OrganizationItem[]>>('/api/organizations');
      return res.data.data ?? [];
    },
  });

  const biddingPackages = useQuery({
    queryKey: ['bidding-packages-lookup'],
    enabled: canBrowseBidding,
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<BiddingPackageItem[]>>('/api/bidding');
      return res.data.data ?? [];
    },
  });

  function biddingPackageLabel(pkg: BiddingPackageItem) {
    const code = pkg.packageCode?.trim();
    const name = pkg.name?.trim();
    if (code && name) return `Gói ${code} - ${name}`;
    return name || code || '—';
  }

  const biddingPackageOptions =
    biddingPackages.data
      ?.map((p) => {
        const code = p.packageCode?.trim();
        if (!code) return null;
        return { value: code, label: biddingPackageLabel(p) };
      })
      .filter((o): o is { value: string; label: string } => o !== null) ?? [];

  const data = devicesQuery.data;
  const listState = { deviceListUrl: `/devices${params.size ? `?${params.toString()}` : ''}` };
  const orgOptions = toOrgSelectOptions(orgs.data);
  const filters = [
    { key: 'search', value: search, label: search, title: 'Tìm kiếm' },
    { key: 'organizationId', value: organizationId, label: orgOptions.find(o => o.value === Number(organizationId))?.label, title: 'Đơn vị' },
    { key: 'statusId', value: statusId, label: masterStatus.data?.find(o => o.id === Number(statusId))?.name, title: 'Trạng thái' },
    { key: 'typeId', value: typeId, label: masterTypes.data?.find(o => o.id === Number(typeId))?.name, title: 'Loại' },
    { key: 'biddingPackageCode', value: biddingPackageCode, label: biddingPackageOptions.find(o => o.value === biddingPackageCode)?.label, title: 'Gói thầu' },
    { key: 'expiringWithinDays', value: inspectionDays, label: `Trong ${inspectionDays} ngày (gồm quá hạn)`, title: 'Kiểm định' },
  ].filter(filter => Boolean(filter.value));

  const removeFilters = (keys: string[]) => {
    const next = new URLSearchParams(params);
    keys.forEach(key => next.delete(key));
    next.delete('page');
    setParams(next);
  };

  const importMutation = useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData();
      form.append('file', file);
      const response = await axiosClient.post<ApiResponse<{ imported: number }>>('/api/devices/import', form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      return response.data.data?.imported ?? 0;
    },
    onSuccess: (imported) => {
      message.success(`Đã nhập ${imported} thiết bị từ Excel.`);
      devicesQuery.refetch();
    },
    onError: (err: unknown) => {
      if (isAxiosError<ApiResponse<ExcelImportReport>>(err)) {
        const report = err.response?.data?.data;
        if (report && Array.isArray(report.rows) && Array.isArray(report.headers)) {
          setImportReport(report);
          return;
        }
      }
      message.error(userMessage(err, 'Nhập thiết bị từ Excel thất bại'));
    },
  });

  return (
    <div>
      {importReport && <ExcelImportReportModal title="Kiểm tra tệp nhập thiết bị" report={importReport}
        onClose={() => setImportReport(null)} />}
      <PageHeader
        title="Danh sách thiết bị"
        subtitle="Tìm kiếm, lọc và quản lý thiết bị y tế"
        extra={
          <Space wrap>
            <Button icon={<QrcodeOutlined />} onClick={() => navigate('/scan-qr')}>Quét QR</Button>
            {canImport && (
              <Upload
                accept=".xlsx"
                disabled={importMutation.isPending}
                showUploadList={false}
                beforeUpload={(file) => {
                  importMutation.mutate(file);
                  return Upload.LIST_IGNORE;
                }}
              >
                <Button icon={<UploadOutlined />} loading={importMutation.isPending}>
                  Nhập từ Excel
                </Button>
              </Upload>
            )}
            {canCreate && <Link to="/devices/new" state={listState}>
              <Button type="primary" icon={<PlusOutlined />} size="middle">
                Thêm thiết bị
              </Button>
            </Link>}
          </Space>
        }
      />
      <div className="app-filter-bar">
        <Space wrap size="middle">
          <Input.Search
            key={search}
            aria-label="Tìm thiết bị"
            placeholder="Tìm ID, mã định danh, serial, tên..."
            allowClear
            defaultValue={search}
            enterButton={<SearchOutlined />}
            onSearch={(v) => {
              const next = new URLSearchParams(params);
              next.set('page', '1');
              if (v) next.set('search', v);
              else next.delete('search');
              setParams(next);
            }}
            style={{ width: 340 }}
          />
          <Select
            placeholder="Đơn vị sử dụng"
            allowClear
            showSearch
            optionFilterProp="label"
            style={{ width: 200 }}
            value={organizationId ? Number(organizationId) : undefined}
            options={orgOptions}
            onChange={(v) => {
              const next = new URLSearchParams(params);
              next.set('page', '1');
              if (v) next.set('organizationId', String(v));
              else next.delete('organizationId');
              setParams(next);
            }}
          />
          <Select
            placeholder="Trạng thái"
            allowClear
            style={{ width: 180 }}
            value={statusId ? Number(statusId) : undefined}
            options={masterStatus.data?.map((s) => ({ value: s.id, label: s.name }))}
            onChange={(v) => {
              const next = new URLSearchParams(params);
              next.set('page', '1');
              if (v) next.set('statusId', String(v));
              else next.delete('statusId');
              setParams(next);
            }}
          />
          <Select
            placeholder="Loại thiết bị"
            allowClear
            style={{ width: 180 }}
            value={typeId ? Number(typeId) : undefined}
            options={masterTypes.data?.map((t) => ({ value: t.id, label: t.name }))}
            onChange={(v) => {
              const next = new URLSearchParams(params);
              next.set('page', '1');
              if (v) next.set('typeId', String(v));
              else next.delete('typeId');
              setParams(next);
            }}
          />
          {canBrowseBidding && <Select
            placeholder="Gói thầu"
            allowClear
            showSearch
            optionFilterProp="label"
            loading={biddingPackages.isLoading}
            style={{ width: 320 }}
            value={biddingPackageCode || undefined}
            options={biddingPackageOptions}
            onChange={(v) => {
              const next = new URLSearchParams(params);
              next.set('page', '1');
              if (v) next.set('biddingPackageCode', v);
              else next.delete('biddingPackageCode');
              setParams(next);
            }}
          />}
          <Select
            aria-label="Hạn kiểm định"
            placeholder="Hạn kiểm định"
            allowClear
            style={{ width: 245 }}
            value={inspectionDays}
            options={[30, 60, 90].map(value => ({ value, label: `Trong ${value} ngày (gồm quá hạn)` }))}
            onChange={(value) => {
              if (!value) return removeFilters(['expiringWithinDays']);
              const next = new URLSearchParams(params);
              next.set('expiringWithinDays', String(value));
              next.delete('page');
              setParams(next);
            }}
          />
        </Space>
      </div>
      {filters.length > 0 && (
        <div className="device-filter-summary" aria-label="Bộ lọc đang áp dụng">
          {filters.map(({ key, label, value, title }) => (
            <Button key={key} size="small" onClick={() => removeFilters([key])}
              aria-label={`Bỏ lọc ${title}: ${label || value}`}>
              {title}: {label || value} ×
            </Button>
          ))}
          <Button size="small" type="link" onClick={() => removeFilters(filters.map(filter => filter.key))}>Xóa bộ lọc</Button>
        </div>
      )}
      {devicesQuery.isError && (
        <Alert showIcon type="error" message={userMessage(devicesQuery.error, 'Không tải được danh sách thiết bị.')}
          action={<Button size="small" onClick={() => devicesQuery.refetch()}>Thử lại</Button>} />
      )}
      <Card className="app-card" bodyStyle={{ padding: 0 }}>
        <Table
          rowKey="id"
          size="middle"
          tableLayout="fixed"
          loading={devicesQuery.isLoading}
          dataSource={data?.items ?? []}
          scroll={{ x: 830 }}
          locale={{ emptyText: filters.length ? 'Không có thiết bị phù hợp bộ lọc' : 'Chưa có thiết bị để hiển thị' }}
          pagination={{
            current: page,
            pageSize,
            total: data?.totalCount ?? 0,
            showSizeChanger: true,
            pageSizeOptions: ['10', '20', '50', '100'],
            showTotal: (t) => `Tổng ${t} thiết bị`,
            onChange: (nextPage, nextSize) => {
              const size = nextSize || pageSize;
              const next = new URLSearchParams(params);
              const sizeChanged = size !== pageSize;
              next.set('page', String(sizeChanged ? 1 : nextPage));
              if (size === 20) next.delete('pageSize');
              else next.set('pageSize', String(size));
              setParams(next);
            },
          }}
          columns={[
            {
              title: 'Mã / ID',
              width: 110,
              ellipsis: true,
              render: (_, row) => (
                <Link to={`/devices/${row.id}`} state={listState}>
                  {row.deviceCode?.trim() || String(row.id)}
                </Link>
              ),
            },
            {
              title: 'Tên thiết bị',
              dataIndex: 'name',
              ellipsis: true,
              render: (name, row) => (
                <Link to={`/devices/${row.id}`} state={listState}>{name || '—'}</Link>
              ),
            },
            { title: 'Loại', dataIndex: 'typeName', width: 140 },
            { title: 'Đơn vị', dataIndex: 'organizationName', ellipsis: true },
            {
              title: 'Trạng thái',
              dataIndex: 'statusName',
              width: 150,
              ellipsis: { showTitle: false },
              render: (t) => {
                if (!t) return '—';
                return (
                  <Tooltip title={t}>
                    <StatusTag label={t} className="device-list-status-tag">
                      <span className="device-list-status-text">{t}</span>
                    </StatusTag>
                  </Tooltip>
                );
              },
            },
            {
              title: 'Hạn kiểm định',
              dataIndex: 'inspectionExpiryDate',
              width: 120,
              align: 'right',
              render: (d) => (d ? dayjs(d).format('DD/MM/YYYY') : '—'),
            },
            {
              title: 'Thao tác',
              width: 100,
              render: (_, row) => hasPermission(user, 'devices.update', true)
                ? <Link to={`/devices/${row.id}/edit`} state={listState}>Chỉnh sửa</Link> : null,
            },
          ]}
        />
      </Card>
    </div>
  );
}
