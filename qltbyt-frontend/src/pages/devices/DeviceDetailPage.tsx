import {
  Alert,
  Button,
  Card,
  Descriptions,
  Dropdown,
  Empty,
  Form,
  Input,
  InputNumber,
  List,
  Modal,
  Segmented,
  Space,
  Table,
  Tabs,
  Upload,
  message,
} from 'antd';
import {
  EditOutlined,
  FileOutlined,
  RollbackOutlined,
  SwapOutlined,
  ToolOutlined,
  UploadOutlined,
  WarningOutlined,
  PrinterOutlined,
  PlusOutlined,
  DownOutlined,
} from '@ant-design/icons';
import { useState, useEffect } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dayjs from 'dayjs';
import axiosClient from '@/api/axiosClient';
import { userMessage } from '@/utils/userMessage';
import type { ApiResponse, DeviceDetail, DeviceListItem, OrganizationItem, PagedResult } from '@/types/api';
import type { EventListItem } from '@/types/events';
import type { DeviceHistoryItem, DeviceSupplyItem, LegalDocumentItem } from '@/types/phase3';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { QueryFailure } from '@/components/QueryFailure';
import { StatusTag } from '@/components/StatusTag';
import { DeviceReportModal } from '@/components/DeviceReportModal';
import { ResolveEventModal } from '@/components/ResolveEventModal';
import { TransferDeviceModal } from '@/components/TransferDeviceModal';
import { DeviceCameraCapture } from '@/components/DeviceCameraCapture';
import { DeviceUsageLogsPanel } from '@/components/DeviceUsageLogsPanel';
import { CatalogExcelImport } from '@/components/CatalogExcelImport';
import { DeviceLifecyclePanel } from '@/components/DeviceLifecyclePanel';
import { useAuthStore } from '@/store/authStore';
import { hasPermission } from '@/utils/permissions';
import { ProtectedFileLink } from '@/components/ProtectedFileLink';
import { apiUrl } from '@/utils/apiBase';
import { deviceListUrl } from '@/utils/deviceNavigation';
import { isAxiosError } from 'axios';

/** Surface Pro / tablet (~1200–1400px CSS): tối đa 2 cột; màn hẹp 1 cột; desktop rộng 3 cột. */
const DEVICE_DETAIL_DESC_COLUMNS = {
  xs: 1,
  sm: 1,
  md: 2,
  lg: 2,
  xl: 2,
  xxl: 3,
} as const;

function fileUrl(path?: string) {
  if (!path) return '#';
  const normalized = path.replace(/\\/g, '/');
  if (/^Captures\//i.test(normalized)) {
    return apiUrl(`/captures/${normalized.replace(/^Captures\//i, '')}`);
  }
  if (/^HDBaotri\//i.test(normalized)) {
    return apiUrl(`/hdbaotri/${normalized.replace(/^HDBaotri\//i, '')}`);
  }
  const files = normalized.replace(/^FILELUU[/\\]/i, '');
  return apiUrl(`/files/${files}`);
}

function maintenanceContractUrl(deviceId: number, fileName?: string) {
  if (!fileName?.trim()) return undefined;
  return apiUrl(`/hdbaotri/${deviceId}/${encodeURIComponent(fileName.trim())}`);
}

const PROCUREMENT_LABELS: Record<string, string> = {
  '1': 'Nguồn dự án',
  '2': 'Quỹ phát triển sự nghiệp',
  '3': 'Tài trợ - viện trợ',
  '4': 'Nguồn ngân sách',
  '5': 'Nguồn vay kích cầu',
};

const MAINTENANCE_LABELS: Record<number, string> = {
  1: 'Tự bảo trì',
  2: 'Bảo trì cơ bản',
  3: 'Bảo trì trọn gói',
  4: 'Bảo trì cơ bản có thay thế linh kiện',
};

const DEVICE_SECTIONS = [
  { label: 'Vòng đời & lịch sử', tabs: ['lifecycle', 'history', 'children'] },
  { label: 'Hồ sơ & tài liệu', tabs: ['legal', 'files', 'camera', 'qr'] },
  { label: 'Sử dụng & vật tư', tabs: ['usage', 'supplies'] },
];

function formatMarker(raw?: string) {
  if (!raw?.trim()) return '—';
  const d = dayjs(raw);
  return d.isValid() ? d.format('DD/MM/YYYY') : raw;
}

function formatMoney(raw?: string) {
  if (!raw?.trim()) return '—';
  const n = Number(String(raw).replace(/,/g, ''));
  return Number.isFinite(n) ? n.toLocaleString('vi-VN') : raw;
}

export function DeviceDetailPage() {
  const [reportOpen, setReportOpen] = useState(false);
  const [transferOpen, setTransferOpen] = useState(false);
  const [resolveEvent, setResolveEvent] = useState<EventListItem | null>(null);
  const [pendingEvents, setPendingEvents] = useState<EventListItem[] | null>(null);
  const [openingResolve, setOpeningResolve] = useState(false);
  const [section, setSection] = useState(0);
  const [activeTab, setActiveTab] = useState(DEVICE_SECTIONS[0].tabs[0]);
  const { id } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const backToList = deviceListUrl(location.state);
  const deviceId = Number(id);
  const queryClient = useQueryClient();
  const user = useAuthStore((s) => s.user);
  const staff = user?.role === 'Admin' || user?.role === 'Technician';
  const can = (code: string, legacy = staff) => hasPermission(user, code, legacy);
  const [qrForm] = Form.useForm();
  const [supplyForm] = Form.useForm();
  const [childForm] = Form.useForm();

  const resolveMutation = useMutation({
    mutationFn: async ({
      id,
      payload,
    }: {
      id: number;
      payload: { resolutionContent: string; cost?: number };
    }) => {
      await axiosClient.put(`/api/events/${id}`, payload);
    },
    onSuccess: () => {
      message.success('Cập nhật xử lý thành công');
      setResolveEvent(null);
      setPendingEvents(null);
      queryClient.invalidateQueries({ queryKey: ['events'] });
      queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
      queryClient.invalidateQueries({ queryKey: ['device-history', deviceId] });
      queryClient.invalidateQueries({ queryKey: ['device-lifecycle', deviceId] });
    },
    onError: error => message.error(userMessage(error, 'Không lưu được kết quả xử lý. Vui lòng thử lại.')),
  });

  const openResolve = async () => {
    setOpeningResolve(true);
    try {
      const res = await axiosClient.get<ApiResponse<PagedResult<EventListItem>>>(
        `/api/events?deviceId=${deviceId}&statusId=1&page=1&pageSize=100`,
      );
      const items = res.data.data?.items ?? [];
      if (items.length === 0) {
        message.info('Thiết bị này không có sự cố đang chờ xử lý');
        return;
      }
      if (items.length === 1) {
        setResolveEvent(items[0]);
        return;
      }
      setPendingEvents(items);
    } catch (error) {
      message.error(userMessage(error, 'Không tải được sự cố của thiết bị.'));
    } finally {
      setOpeningResolve(false);
    }
  };

  const deviceQuery = useQuery({
    queryKey: ['device', deviceId],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<DeviceDetail>>(`/api/devices/${deviceId}`);
      return res.data.data!;
    },
    enabled: deviceId > 0,
  });

  const childrenQuery = useQuery({
    queryKey: ['device-children', deviceId],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<DeviceListItem[]>>(
        `/api/devices/${deviceId}/children`,
      );
      return res.data.data ?? [];
    },
    enabled: deviceId > 0,
  });

  const historyQuery = useQuery({
    queryKey: ['device-history', deviceId],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<DeviceHistoryItem[]>>(
        `/api/devices/${deviceId}/history`,
      );
      return res.data.data ?? [];
    },
    enabled: deviceId > 0,
  });

  const suppliesQuery = useQuery({
    queryKey: ['device-supplies', deviceId],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<DeviceSupplyItem[]>>(
        `/api/devices/${deviceId}/supplies`,
      );
      return res.data.data ?? [];
    },
    enabled: deviceId > 0,
  });

  const legalQuery = useQuery({
    queryKey: ['device-legal', deviceId],
    queryFn: async () => {
      try {
        const res = await axiosClient.get<ApiResponse<LegalDocumentItem>>(
          `/api/devices/${deviceId}/legal-document`,
        );
        return res.data.data ?? null;
      } catch (error) {
        if (isAxiosError(error) && error.response?.status === 404) return null;
        throw error;
      }
    },
    enabled: deviceId > 0,
  });

  const orgsQuery = useQuery({
    queryKey: ['organizations'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<OrganizationItem[]>>('/api/organizations');
      return res.data.data ?? [];
    },
    enabled: transferOpen,
  });

  const uploadMutation = useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData();
      form.append('file', file);
      await axiosClient.post(`/api/devices/${deviceId}/files`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
    },
    onSuccess: () => {
      message.success('Tải lên tài liệu thành công');
      queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
    },
    onError: () => message.error('Tải lên thất bại'),
  });

  const uploadContractMutation = useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData();
      form.append('file', file);
      await axiosClient.post(`/api/devices/${deviceId}/maintenance-contract`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
    },
    onSuccess: () => {
      message.success('Tải hợp đồng bảo trì thành công');
      queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
    },
    onError: (err: { response?: { data?: { message?: string } } }) => {
      message.error(userMessage(err, 'Tải hợp đồng bảo trì thất bại'));
    },
  });

  const transferMutation = useMutation({
    mutationFn: async (values: {
      toOrganizationId: number;
      handoverOrganizationId?: number;
      note?: string;
    }) => {
      await axiosClient.post(`/api/devices/${deviceId}/transfer`, values);
    },
    onSuccess: () => {
      message.success('Chuyển giao thiết bị thành công');
      setTransferOpen(false);
      queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
      queryClient.invalidateQueries({ queryKey: ['device-history', deviceId] });
    },
    onError: (err: { response?: { data?: { message?: string } } }) => {
      message.error(err.response?.data?.message ?? 'Chuyển giao thất bại');
    },
  });

  const qrMutation = useMutation({
    mutationFn: async (values: { qrCode?: string; nfc?: string }) => {
      await axiosClient.put(`/api/devices/${deviceId}/qr`, values);
    },
    onSuccess: () => {
      message.success('Cập nhật mã QR/NFC thành công');
      queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
    },
    onError: () => message.error('Cập nhật thất bại'),
  });

  const addSupplyMutation = useMutation({
    mutationFn: async (values: { name: string; unit?: string; quantity?: number }) => {
      await axiosClient.post(`/api/devices/${deviceId}/supplies`, values);
    },
    onSuccess: () => {
      message.success('Thêm vật tư thành công');
      supplyForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['device-supplies', deviceId] });
    },
    onError: (err: { response?: { data?: { message?: string } } }) => {
      message.error(err.response?.data?.message ?? 'Thêm vật tư thất bại');
    },
  });

  const downloadSupplyTemplate = useMutation({
    mutationFn: async () => {
      const response = await axiosClient.get<Blob>('/api/devices/supplies/import-template', {
        responseType: 'blob',
      });
      const url = URL.createObjectURL(response.data);
      const link = document.createElement('a');
      link.href = url;
      link.download = 'Mau_vat_tu_di_kem.xlsx';
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    onError: () => message.error('Không tải được mẫu Excel vật tư.'),
  });

  const deleteSupplyMutation = useMutation({
    mutationFn: async (supplyId: number) => {
      await axiosClient.delete(`/api/devices/${deviceId}/supplies/${supplyId}`);
    },
    onSuccess: () => {
      message.success('Đã xóa vật tư');
      queryClient.invalidateQueries({ queryKey: ['device-supplies', deviceId] });
    },
    onError: () => message.error('Xóa thất bại'),
  });

  const createChildMutation = useMutation({
    mutationFn: async (values: { deviceCode?: string; name: string }) => {
      const parent = deviceQuery.data;
      if (!parent?.id) throw new Error('no parent');
      // Thietbichinh lưu ID thiết bị cha (thay MaTB).
      await axiosClient.post('/api/devices', {
        deviceCode: values.deviceCode?.trim() || undefined,
        name: values.name.trim(),
        typeId: parent.typeId ?? 1,
        organizationId: parent.organizationId ?? 1,
        statusId: parent.statusId ?? 1,
        parentDeviceCode: String(parent.id),
      });
    },
    onSuccess: () => {
      message.success('Đã thêm thiết bị con');
      childForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['device-children', deviceId] });
    },
    onError: (err: { response?: { data?: { message?: string } } }) => {
      message.error(err.response?.data?.message ?? 'Thêm thiết bị con thất bại');
    },
  });

  const uploadLegalFileMutation = useMutation({
    mutationFn: async (file: File) => {
      const legalId = legalQuery.data?.id;
      if (!legalId) throw new Error('no legal');
      const form = new FormData();
      form.append('file', file);
      await axiosClient.post(`/api/legal-documents/${legalId}/file`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
    },
    onSuccess: () => {
      message.success('Tải file hồ sơ thành công');
      queryClient.invalidateQueries({ queryKey: ['device-legal', deviceId] });
    },
    onError: () => message.error('Tải file thất bại'),
  });

  const firstCode = deviceQuery.data?.codes?.[0];

  useEffect(() => {
    if (firstCode) {
      qrForm.setFieldsValue({ qrCode: firstCode.qrCode, nfc: firstCode.nfc });
    }
  }, [deviceId, firstCode?.qrCode, firstCode?.nfc, qrForm]);

  if (!Number.isSafeInteger(deviceId) || deviceId <= 0) {
    return (
      <Card className="app-card">
        <Empty description="Mã thiết bị không hợp lệ" />
      </Card>
    );
  }

  if (deviceQuery.isLoading) return <LoadingCenter />;

  if (deviceQuery.isError || !deviceQuery.data) {
    const missing = isAxiosError(deviceQuery.error) && deviceQuery.error.response?.status === 404;
    return (
      <Card className="app-card">
        {missing ? <Empty description="Không tìm thấy thiết bị hoặc thiết bị nằm ngoài phạm vi được phép xem" />
          : <QueryFailure error={deviceQuery.error} fallback="Không tải được hồ sơ thiết bị."
            onRetry={() => deviceQuery.refetch()} loading={deviceQuery.isFetching} />}
        <Link to={backToList}>
          <Button style={{ marginTop: 16 }}>Quay lại danh sách</Button>
        </Link>
      </Card>
    );
  }

  const d = deviceQuery.data;
  const inspection = d.inspectionExpiryDate ? dayjs(d.inspectionExpiryDate) : null;
  const inspectionOverdue = inspection?.isValid() && inspection.isBefore(dayjs(), 'day');
  const inspectionSoon = inspection?.isValid() && !inspectionOverdue && inspection.diff(dayjs().startOf('day'), 'day') <= 30;
  const eventSearch = new URLSearchParams({ deviceId: String(d.id), deviceCode: d.deviceCode || String(d.id) });

  return (
    <div className="device-workspace">
      <div className="device-workspace-heading">
      <PageHeader
        title={d.name || 'Chi tiết thiết bị'}
        subtitle={`ID: ${d.id}${d.deviceCode && d.deviceCode !== String(d.id) ? ` · Mã: ${d.deviceCode}` : ''}`}
        crumbs={[
          { title: 'Thiết bị', href: backToList },
          { title: d.deviceCode || String(d.id) },
        ]}
        extra={
          <Space wrap>
            <Button icon={<RollbackOutlined />} onClick={() => navigate(backToList)}>Quay lại danh sách</Button>
            {can('devices.update', true) && <Button icon={<EditOutlined />} onClick={() => navigate(`/devices/${deviceId}/edit`, { state: { deviceListUrl: backToList } })}>
              Sửa thiết bị
            </Button>}
            {(can('devices.transfer') || can('devices.print')) && <Dropdown trigger={['click']}
                menu={{
                  items: [
                      { key: 'transfer', label: 'Chuyển giao', icon: <SwapOutlined />, disabled: !can('devices.transfer') },
                      {
                        key: 'print', label: 'In phiếu', icon: <PrinterOutlined />, disabled: !can('devices.print'),
                        children: [
                          { key: 'repair', label: 'Phiếu ghi nhận tình trạng (PSC)' },
                          { key: 'handover', label: 'Biên bản bàn giao (BCKT)' },
                          { key: 'acceptance', label: 'Phiếu ghi nhận xử lý / nghiệm thu (PNT)' },
                        ],
                      },
                  ],
                  onClick: ({ key }) => {
                    if (key === 'transfer') setTransferOpen(true);
                    else navigate(`/devices/${deviceId}/print/${key}`);
                  },
                }}
              >
                <Button>Thao tác khác <DownOutlined /></Button>
              </Dropdown>}
            {can('device_events.create', true) && <Button type={staff ? 'default' : 'primary'} icon={<WarningOutlined />} onClick={() => setReportOpen(true)}>
              Báo sự cố
            </Button>}
            {can('device_events.update') && (
              <Button type="primary" icon={<ToolOutlined />} loading={openingResolve} onClick={openResolve}>
                Xử lý
              </Button>
            )}
          </Space>
        }
      />
        <dl className="device-overview">
          <div><dt>Mã tài sản</dt><dd>{d.identityCode || '—'}</dd></div>
          <div><dt>Serial</dt><dd>{d.serial || '—'}</dd></div>
          <div><dt>Đơn vị sử dụng</dt><dd>{d.organizationName || '—'}</dd></div>
          <div><dt>Vị trí / cơ sở</dt><dd>{d.locationCode || '—'}</dd></div>
          <div><dt>Trạng thái vận hành</dt><dd><StatusTag label={d.statusName} /></dd></div>
          <div><dt>Hạn kiểm định</dt><dd>
            <Space size={[6, 4]} wrap>
              {inspection?.isValid() ? inspection.format('DD/MM/YYYY') : '—'}
              {inspectionOverdue ? <StatusTag label="Quá hạn" /> : inspectionSoon && <StatusTag label="Sắp hết hạn" />}
            </Space>
          </dd></div>
          <div><dt>Mốc bảo trì</dt><dd>{formatMarker(d.maintenanceDueMarker)}</dd></div>
        </dl>
        <Link to={`/events?${eventSearch}`}>Xem sự cố của thiết bị</Link>
      </div>
      <details className="device-details-expander">
        <summary>Thông tin chi tiết và hợp đồng bảo trì</summary>
      <Card className="app-card" title="Thông tin chung">
        <Descriptions
          className="device-detail-descriptions"
          bordered
          size="middle"
          column={DEVICE_DETAIL_DESC_COLUMNS}
        >
          <Descriptions.Item label="ID thiết bị">{d.id}</Descriptions.Item>
          <Descriptions.Item label="Mã thiết bị (MaTB)">
            {d.deviceCode && d.deviceCode !== String(d.id) ? d.deviceCode : '— (dùng ID)'}
          </Descriptions.Item>
          <Descriptions.Item label="Mã định danh">{d.identityCode || '—'}</Descriptions.Item>
          <Descriptions.Item label="Tên thiết bị" span={2}>{d.name || '—'}</Descriptions.Item>
          <Descriptions.Item label="Tên chuyên ngành">{d.specializedName || '—'}</Descriptions.Item>
          <Descriptions.Item label="Loại">{d.typeName || '—'}</Descriptions.Item>
          <Descriptions.Item label="Nhóm thiết bị">{d.deviceGroup || '—'}</Descriptions.Item>
          <Descriptions.Item label="Phân loại">{d.classification || '—'}</Descriptions.Item>
          <Descriptions.Item label="Đơn vị sử dụng">{d.organizationName || '—'}</Descriptions.Item>
          <Descriptions.Item label="Trạng thái">{d.statusName || '—'}</Descriptions.Item>
          <Descriptions.Item label="Tình trạng">{d.conditionNote || '—'}</Descriptions.Item>
          <Descriptions.Item label="Ký hiệu / Model">{d.modelCode || '—'}</Descriptions.Item>
          <Descriptions.Item label="Serial">{d.serial || '—'}</Descriptions.Item>
          <Descriptions.Item label="Thông số kỹ thuật" span={2}>
            {d.technicalSpecs || '—'}
          </Descriptions.Item>
          <Descriptions.Item label="Hãng sản xuất">{d.manufacturer || '—'}</Descriptions.Item>
          <Descriptions.Item label="Nước sản xuất">{d.countryOfOrigin || '—'}</Descriptions.Item>
          <Descriptions.Item label="Năm sản xuất">{d.yearOfManufacture || '—'}</Descriptions.Item>
          <Descriptions.Item label="Cơ sở">{d.locationCode || '—'}</Descriptions.Item>
          <Descriptions.Item label="Nguồn mua sắm">
            {d.procurementSource
              ? PROCUREMENT_LABELS[d.procurementSource] || d.procurementSource
              : '—'}
          </Descriptions.Item>
          <Descriptions.Item label="Hình thức bảo trì">
            {d.maintenanceOrgId != null
              ? MAINTENANCE_LABELS[d.maintenanceOrgId] || String(d.maintenanceOrgId)
              : '—'}
          </Descriptions.Item>
          <Descriptions.Item label="Gói thầu">{d.biddingPackageCode || '—'}</Descriptions.Item>
          <Descriptions.Item label="Số lượng">
            {d.quantity != null ? d.quantity : '—'}
            {d.unit ? ` ${d.unit}` : ''}
          </Descriptions.Item>
          <Descriptions.Item label="Đơn giá">
            <span className="device-detail-nowrap">{formatMoney(d.unitPrice)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Thành tiền / nguyên giá">
            <span className="device-detail-nowrap">{formatMoney(d.totalAmount)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Ngày tiếp nhận">
            <span className="device-detail-nowrap">
              {d.receivedDate ? dayjs(d.receivedDate).format('DD/MM/YYYY') : '—'}
            </span>
          </Descriptions.Item>
          <Descriptions.Item label="Ngày nghiệm thu">
            <span className="device-detail-nowrap">
              {d.acceptanceDate ? dayjs(d.acceptanceDate).format('DD/MM/YYYY') : '—'}
            </span>
          </Descriptions.Item>
          <Descriptions.Item label="Đưa vào sử dụng">
            <span className="device-detail-nowrap">
              {d.putIntoUseMarker ? formatMarker(d.putIntoUseMarker) : d.putIntoUseYear ?? '—'}
            </span>
          </Descriptions.Item>
          <Descriptions.Item label="Mốc bảo hành">
            <span className="device-detail-nowrap">{formatMarker(d.warrantyDueMarker)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Mốc bảo trì">
            <span className="device-detail-nowrap">{formatMarker(d.maintenanceDueMarker)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Mốc hiệu chuẩn">
            <span className="device-detail-nowrap">{formatMarker(d.calibrationDueMarker)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Mốc kiểm định">
            <span className="device-detail-nowrap">{formatMarker(d.inspectionDueMarker)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Hạn kiểm định">
            <span className="device-detail-nowrap">
              {d.inspectionExpiryDate
                ? dayjs(d.inspectionExpiryDate).format('DD/MM/YYYY')
                : '—'}
            </span>
          </Descriptions.Item>
          <Descriptions.Item label="Nhắc trước (ngày)">
            {d.effectiveInspectionReminderDays ?? d.inspectionReminderDays ?? 90}
            {d.inspectionReminderDays == null ? ' (mặc định)' : ''}
          </Descriptions.Item>
          <Descriptions.Item label="Thiết bị chính">{d.parentDeviceCode || '—'}</Descriptions.Item>
          <Descriptions.Item label="Ghi chú" span={2}>{d.note || '—'}</Descriptions.Item>
        </Descriptions>
      </Card>

      <Card className="app-card" title="Hợp đồng bảo trì" style={{ marginTop: 16 }}>
        <Space direction="vertical" size="middle" style={{ width: '100%' }}>
          {d.legalDocumentRef ? (
            <div>
              <FileOutlined style={{ marginRight: 8, color: '#1D7ABF' }} />
              <ProtectedFileLink
                href={maintenanceContractUrl(deviceId, d.legalDocumentRef)}
              >
                {d.legalDocumentRef}
              </ProtectedFileLink>
            </div>
          ) : (
            <Empty
              image={Empty.PRESENTED_IMAGE_SIMPLE}
              description="Chưa có hợp đồng bảo trì"
            />
          )}
          {can('device_files.manage') && (
            <Upload
              showUploadList={false}
              beforeUpload={(file) => {
                uploadContractMutation.mutate(file);
                return false;
              }}
            >
              <Button
                icon={<UploadOutlined />}
                loading={uploadContractMutation.isPending}
              >
                {d.legalDocumentRef ? 'Thay hợp đồng bảo trì' : 'Tải lên hợp đồng bảo trì'}
              </Button>
            </Upload>
          )}
        </Space>
      </Card>
      </details>
      <Card className="app-card" style={{ marginTop: 16 }}>
        <Segmented className="device-section-selector" aria-label="Nhóm thông tin thiết bị"
          options={DEVICE_SECTIONS.map(({ label }, value) => ({ label, value }))}
          value={section}
          onChange={(value) => { setSection(value); setActiveTab(DEVICE_SECTIONS[value].tabs[0]); }} />
        <Tabs
          activeKey={activeTab}
          onChange={setActiveTab}
          items={[
            {
              key: 'lifecycle',
              label: 'Vòng đời thiết bị',
              children: <DeviceLifecyclePanel deviceId={deviceId} />,
            },
            {
              key: 'children',
              label: 'Thiết bị con',
              children: (
                <>
                  {can('devices.create') && (
                    <Card size="small" type="inner" title="Thêm thiết bị con" style={{ marginBottom: 16 }}>
                      <Form
                        form={childForm}
                        layout="inline"
                        onFinish={(v) => createChildMutation.mutate(v)}
                      >
                        <Form.Item name="deviceCode">
                          <Input placeholder="Mã TB (tuỳ chọn)" style={{ width: 160 }} />
                        </Form.Item>
                        <Form.Item name="name" rules={[{ required: true, message: 'Tên TB' }]}>
                          <Input placeholder="Tên thiết bị" style={{ width: 220 }} />
                        </Form.Item>
                        <Form.Item>
                          <Button
                            type="primary"
                            icon={<PlusOutlined />}
                            htmlType="submit"
                            loading={createChildMutation.isPending}
                          >
                            Thêm
                          </Button>
                        </Form.Item>
                      </Form>
                    </Card>
                  )}
                  {(childrenQuery.data ?? []).length === 0 ? (
                    <Empty description="Chưa có thiết bị con" image={Empty.PRESENTED_IMAGE_SIMPLE} />
                  ) : (
                    <List
                      dataSource={childrenQuery.data ?? []}
                      renderItem={(item) => (
                        <List.Item>
                          <Link to={`/devices/${item.id}`}>{item.deviceCode || item.id}</Link>
                          <span style={{ marginLeft: 8, color: '#64748b' }}>{item.name}</span>
                        </List.Item>
                      )}
                    />
                  )}
                </>
              ),
            },
            {
              key: 'files',
              label: 'Tài liệu',
              children: (
                <>
                  <Upload
                    beforeUpload={(file) => {
                      uploadMutation.mutate(file);
                      return false;
                    }}
                    showUploadList={false}
                  >
                    <Button icon={<UploadOutlined />} loading={uploadMutation.isPending}>
                      Tải lên tài liệu
                    </Button>
                  </Upload>
                  <List
                    style={{ marginTop: 16 }}
                    dataSource={d.files}
                    locale={{ emptyText: 'Chưa có tài liệu' }}
                    renderItem={(f) => (
                      <List.Item
                        actions={
                          can('digital_signing.preview') && f.path?.toLowerCase().endsWith('.pdf')
                            ? [
                                <Button
                                  key="sign"
                                  size="small"
                                  onClick={() => navigate(`/devices/${deviceId}/files/${f.id}/sign`)}
                                >
                                  Ký số PDF
                                </Button>,
                              ]
                            : undefined
                        }
                      >
                        <FileOutlined style={{ marginRight: 8, color: '#1D7ABF' }} />
                        <ProtectedFileLink href={fileUrl(f.path)} title={f.description}>
                          {f.path?.split(/[/\\]/).pop() || f.description || 'Tài liệu'}
                        </ProtectedFileLink>
                      </List.Item>
                    )}
                  />
                </>
              ),
            },
            {
              key: 'camera',
              label: 'Chụp ảnh',
              children: can('device_files.manage') ? (
                <DeviceCameraCapture
                  deviceId={deviceId}
                  onDone={() => queryClient.invalidateQueries({ queryKey: ['device', deviceId] })}
                />
              ) : (
                <Empty description="Chỉ kỹ thuật/admin được chụp ảnh" />
              ),
            },
            {
              key: 'history',
              label: 'Lịch sử',
              children: (
                <Table
                  rowKey={(r, i) => `${r.type}-${i}`}
                  loading={historyQuery.isLoading}
                  dataSource={historyQuery.data ?? []}
                  pagination={{ pageSize: 10 }}
                  columns={[
                    { title: 'Loại', dataIndex: 'type', width: 120 },
                    { title: 'Nội dung', dataIndex: 'content', ellipsis: true },
                    {
                      title: 'Thời gian',
                      dataIndex: 'timestamp',
                      width: 160,
                      render: (t) => (t ? dayjs(t).format('DD/MM/YYYY HH:mm') : '—'),
                    },
                    { title: 'Người thực hiện', dataIndex: 'actor', width: 140 },
                  ]}
                />
              ),
            },
            {
              key: 'legal',
              label: 'Hồ sơ pháp lý',
              children: legalQuery.isLoading ? (
                <LoadingCenter />
              ) : legalQuery.isError ? (
                <Alert showIcon type="error"
                  message={userMessage(legalQuery.error, 'Không tải được hồ sơ pháp lý.')}
                  action={<Button size="small" onClick={() => legalQuery.refetch()}>Thử lại</Button>} />
              ) : !legalQuery.data ? (
                <Empty description="Chưa có hồ sơ pháp lý">
                  {can('legal_documents.read') && (
                    <Link to="/legal-documents">
                      <Button type="link">Quản lý hồ sơ pháp lý</Button>
                    </Link>
                  )}
                </Empty>
              ) : (
                <>
                  <Descriptions
                    className="device-detail-descriptions"
                    bordered
                    size="small"
                    column={DEVICE_DETAIL_DESC_COLUMNS}
                  >
                    <Descriptions.Item label="Giấy kiểm định">
                      {legalQuery.data.inspectionCertificate || '—'}
                    </Descriptions.Item>
                    <Descriptions.Item label="Giấy nhập khẩu">
                      {legalQuery.data.importPermit || '—'}
                    </Descriptions.Item>
                    <Descriptions.Item label="Giấy lưu hành">
                      {legalQuery.data.circulationPermit || '—'}
                    </Descriptions.Item>
                    <Descriptions.Item label="Giá có VAT">
                      <span className="device-detail-nowrap">
                        {legalQuery.data.priceWithVat != null
                          ? Number(legalQuery.data.priceWithVat).toLocaleString('vi-VN')
                          : '—'}
                      </span>
                    </Descriptions.Item>
                    <Descriptions.Item label="Thông tin gói thầu" span={2}>
                      {legalQuery.data.biddingInfo || '—'}
                    </Descriptions.Item>
                    <Descriptions.Item label="Thiết bị (HS)" span={2}>
                      {legalQuery.data.deviceDisplayName ||
                        legalQuery.data.deviceCode ||
                        legalQuery.data.deviceCodes ||
                        '—'}
                    </Descriptions.Item>
                  </Descriptions>
                  {legalQuery.data.filePath && (
                    <div style={{ marginTop: 12 }}>
                      <FileOutlined style={{ marginRight: 8 }} />
                      <ProtectedFileLink href={fileUrl(legalQuery.data.filePath)}>
                        Tài liệu hồ sơ
                      </ProtectedFileLink>
                    </div>
                  )}
                  {can('device_files.manage') && (
                    <Space style={{ marginTop: 16 }}>
                      <Upload
                        showUploadList={false}
                        beforeUpload={(file) => {
                          uploadLegalFileMutation.mutate(file);
                          return false;
                        }}
                      >
                        <Button icon={<UploadOutlined />} loading={uploadLegalFileMutation.isPending}>
                          Tải file hồ sơ
                        </Button>
                      </Upload>
                      <Link to="/legal-documents">
                        <Button>Mở danh sách hồ sơ</Button>
                      </Link>
                    </Space>
                  )}
                </>
              ),
            },
            {
              key: 'usage',
              label: 'Nhật ký sử dụng',
              children: (
                can('usage_logs.read', true)
                  ? <DeviceUsageLogsPanel deviceId={deviceId} canEdit={can('usage_logs.create')} />
                  : null
              ),
            },
            {
              key: 'supplies',
              label: 'Vật tư đi kèm',
              children: (
                <>
                  {(can('device_supplies.manage') || can('device_supplies.import')) && (
                    <Card size="small" type="inner" title="Thêm vật tư đi kèm" style={{ marginBottom: 16 }}>
                      {can('device_supplies.import') && <Space wrap style={{ marginBottom: 12 }}>
                        <Button loading={downloadSupplyTemplate.isPending} onClick={() => downloadSupplyTemplate.mutate()}>
                          Tải mẫu Excel
                        </Button>
                        <CatalogExcelImport
                          endpoint={`/api/devices/${deviceId}/supplies/import`}
                          label="vật tư đi kèm"
                          onImported={() => queryClient.invalidateQueries({ queryKey: ['device-supplies', deviceId] })}
                        />
                      </Space>}
                      {can('device_supplies.manage') && <Form
                        form={supplyForm}
                        layout="inline"
                        onFinish={(v) => addSupplyMutation.mutate(v)}
                      >
                        <Form.Item name="name" rules={[{ required: true, message: 'Tên vật tư' }]}>
                          <Input placeholder="Tên vật tư" style={{ width: 200 }} />
                        </Form.Item>
                        <Form.Item name="unit">
                          <Input placeholder="Đơn vị" style={{ width: 100 }} />
                        </Form.Item>
                        <Form.Item name="quantity">
                          <InputNumber placeholder="SL" min={0} style={{ width: 100 }} />
                        </Form.Item>
                        <Form.Item>
                          <Button
                            type="primary"
                            icon={<PlusOutlined />}
                            htmlType="submit"
                            loading={addSupplyMutation.isPending}
                          >
                            Thêm
                          </Button>
                        </Form.Item>
                      </Form>}
                    </Card>
                  )}
                  <Table
                    rowKey="id"
                    dataSource={suppliesQuery.data ?? []}
                    pagination={false}
                    columns={[
                      { title: 'Tên vật tư', dataIndex: 'name' },
                      { title: 'Đơn vị', dataIndex: 'unit' },
                      { title: 'Số lượng', dataIndex: 'quantity' },
                      ...(can('device_supplies.manage')
                        ? [
                            {
                              title: '',
                              width: 80,
                              render: (_: unknown, r: DeviceSupplyItem) => (
                                <Button
                                  size="small"
                                  danger
                                  onClick={() => deleteSupplyMutation.mutate(r.id)}
                                >
                                  Xóa
                                </Button>
                              ),
                            },
                          ]
                        : []),
                    ]}
                  />
                </>
              ),
            },
            {
              key: 'qr',
              label: 'QR / NFC',
              children: (
                <Form
                  form={qrForm}
                  layout="vertical"
                  initialValues={{
                    qrCode: firstCode?.qrCode,
                    nfc: firstCode?.nfc,
                  }}
                  onFinish={(v) => qrMutation.mutate(v)}
                >
                  <Form.Item name="qrCode" label="Mã QR">
                    <Input placeholder="Nội dung mã QR" />
                  </Form.Item>
                  <Form.Item name="nfc" label="Mã NFC">
                    <Input placeholder="Mã NFC (nếu có)" />
                  </Form.Item>
                  {can('devices.update') && (
                    <Button type="primary" htmlType="submit" loading={qrMutation.isPending}>
                      Lưu mã
                    </Button>
                  )}
                </Form>
              ),
            },
          ].filter(item => DEVICE_SECTIONS[section].tabs.includes(item.key))}
        />
      </Card>
      <DeviceReportModal
        open={reportOpen}
        deviceId={deviceId}
        onClose={() => setReportOpen(false)}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['events'] });
          queryClient.invalidateQueries({ queryKey: ['device-history', deviceId] });
          queryClient.invalidateQueries({ queryKey: ['device-lifecycle', deviceId] });
        }}
      />
      <Modal
        title="Sự cố đang chờ xử lý"
        open={pendingEvents !== null}
        onCancel={() => setPendingEvents(null)}
        footer={null}
        destroyOnClose
        width={720}
      >
        <Table
          size="small"
          rowKey="id"
          dataSource={pendingEvents ?? []}
          pagination={false}
          columns={[
            {
              title: 'Thời gian',
              width: 150,
              render: (_, row) =>
                row.eventDateTime ? dayjs(row.eventDateTime).format('DD/MM/YYYY HH:mm') : '—',
            },
            { title: 'Nội dung', dataIndex: 'content', ellipsis: true },
            {
              title: '',
              width: 90,
              render: (_, row) => (
                <Button
                  size="small"
                  type="link"
                  onClick={() => {
                    setPendingEvents(null);
                    setResolveEvent(row);
                  }}
                >
                  Xử lý
                </Button>
              ),
            },
          ]}
        />
      </Modal>
      <ResolveEventModal
        open={resolveEvent !== null}
        event={resolveEvent}
        loading={resolveMutation.isPending}
        onClose={() => setResolveEvent(null)}
        onSubmit={(payload) => {
          if (!resolveEvent) return;
          resolveMutation.mutate({ id: resolveEvent.id, payload });
        }}
      />
      <TransferDeviceModal
        open={transferOpen}
        organizations={orgsQuery.data ?? []}
        loading={transferMutation.isPending}
        onClose={() => setTransferOpen(false)}
        onSubmit={(v) => transferMutation.mutate(v)}
      />
    </div>
  );
}
