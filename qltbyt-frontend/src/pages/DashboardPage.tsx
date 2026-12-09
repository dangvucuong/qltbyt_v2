import { useMemo } from 'react';
import { Alert, Button, Card, Col, Row, Statistic, Table } from 'antd';
import {
  ApartmentOutlined,
  ArrowRightOutlined,
  AlertOutlined,
  BarChartOutlined,
  CheckCircleOutlined,
  DatabaseOutlined,
  FileSearchOutlined,
  MedicineBoxOutlined,
  QrcodeOutlined,
  TeamOutlined,
} from '@ant-design/icons';
import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import type { ReactNode } from 'react';
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  Tooltip,
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
  Legend,
} from 'recharts';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, DashboardSummary, EventListItem, PagedResult } from '@/types/api';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { MEASURE_COLORS, colorsForLabels } from '@/utils/chartColors';
import { useAuthStore } from '@/store/authStore';
import { hasPermission, canAccessAdmin, canAccessReports, getAccountType } from '@/utils/permissions';
import { userMessage } from '@/utils/userMessage';
import { brand } from '@/theme/appTheme';

const INSPECTION_DAYS = 90;
const inspectionUrl = `/devices?expiringWithinDays=${INSPECTION_DAYS}`;
const pendingUrl = '/events?statusId=1';

function Shortcut({ to, icon, title, description, primary }: {
  to: string;
  icon: ReactNode;
  title: string;
  description: string;
  primary?: boolean;
}) {
  return (
    <Link to={to} className={`dashboard-shortcut${primary ? ' dashboard-shortcut-primary' : ''}`}>
      <span className="dashboard-shortcut-icon" aria-hidden="true">{icon}</span>
      <span>
        <strong>{title}</strong>
        <small>{description}</small>
      </span>
      <ArrowRightOutlined className="dashboard-shortcut-arrow" aria-hidden="true" />
    </Link>
  );
}

export function DashboardPage() {
  const user = useAuthStore(s => s.user);
  const isLeadership = getAccountType(user) === 0;
  const canResolve = hasPermission(user, 'device_events.update', user?.role === 'Admin' || user?.role === 'Technician');
  const showReports = canAccessReports(user);
  const showAdmin = canAccessAdmin(user);
  const summaryQuery = useQuery({
    queryKey: ['dashboard', INSPECTION_DAYS, user?.id],
    enabled: !!user,
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<DashboardSummary>>(
        `/api/dashboard/summary?expiringWithinDays=${INSPECTION_DAYS}`,
      );
      return res.data.data;
    },
  });
  const pendingQuery = useQuery({
    queryKey: ['events', 'dashboard-pending', user?.id],
    enabled: canResolve || showReports,
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<PagedResult<EventListItem>>>(
        '/api/events?statusId=1&page=1&pageSize=1',
      );
      return res.data.data?.totalCount;
    },
  });

  const summary = summaryQuery.data;
  const statusRows = summary?.byStatus ?? [];
  const typeRows = summary?.byType ?? [];
  const statusKey = statusRows.map((row) => row.label).join('\u0001');
  const typeKey = typeRows.map((row) => row.label).join('\u0001');
  const statusColors = useMemo(
    () => colorsForLabels(statusKey ? statusKey.split('\u0001') : [], true),
    [statusKey],
  );
  const typeColors = useMemo(
    () => colorsForLabels(typeKey ? typeKey.split('\u0001') : []),
    [typeKey],
  );

  return (
    <div className="dashboard-workspace">
      <PageHeader
        title="Tổng quan"
        subtitle={isLeadership ? 'Theo dõi thiết bị, kiểm định và công việc theo đơn vị'
          : canResolve ? 'Mở nhanh việc cần xử lý và thiết bị đến hạn kiểm định'
          : 'Tìm thiết bị và theo dõi yêu cầu trong phạm vi của bạn'}
      />
      <section className="dashboard-workspace-section" aria-labelledby="dashboard-actions">
        <h2 id="dashboard-actions">Truy cập nhanh</h2>
        <div className="dashboard-shortcut-grid">
          {canResolve ? (
            <Shortcut to={pendingUrl} icon={<AlertOutlined />} title="Sự cố chờ xử lý"
              description="Xem hàng đợi và mở yêu cầu cần xử lý" primary />
          ) : (
            <Shortcut to="/scan-qr" icon={<QrcodeOutlined />} title="Quét QR thiết bị"
              description="Mở hồ sơ thiết bị để xem thông tin hoặc báo sự cố" primary />
          )}
          <Shortcut to="/devices" icon={<MedicineBoxOutlined />} title="Danh sách thiết bị"
            description="Tìm theo mã, serial hoặc tên thiết bị" />
          {showReports ? (
            <Shortcut to={inspectionUrl} icon={<CheckCircleOutlined />} title="Theo dõi kiểm định"
              description="Xem thiết bị đến hạn trong 90 ngày, gồm quá hạn" />
          ) : (
            <Shortcut to="/events" icon={<FileSearchOutlined />} title="Sự cố và yêu cầu"
              description="Xem trạng thái xử lý trong phạm vi được phân quyền" />
          )}
          {isLeadership && showReports && (
            <Shortcut to="/reports" icon={<BarChartOutlined />} title="Báo cáo thiết bị"
              description="Theo dõi số liệu tổng hợp và xuất báo cáo" />
          )}
        </div>
      </section>
      {showAdmin && (
        <section className="dashboard-workspace-section" aria-labelledby="dashboard-admin">
          <h2 id="dashboard-admin">Quản trị hệ thống</h2>
          <div className="dashboard-admin-links">
            <Link to="/users"><TeamOutlined /> Tài khoản</Link>
            <Link to="/organizations"><ApartmentOutlined /> Đơn vị</Link>
            <Link to="/admin/master"><DatabaseOutlined /> Danh mục</Link>
            <Link to="/admin/system-logs"><FileSearchOutlined /> Nhật ký hệ thống</Link>
          </div>
        </section>
      )}
      <section className="dashboard-workspace-section" aria-labelledby="dashboard-metrics">
        <h2 id="dashboard-metrics">Tình hình thiết bị</h2>
      {summaryQuery.isLoading ? <LoadingCenter /> : summaryQuery.isError ? (
        <Alert showIcon type="error" message={userMessage(summaryQuery.error, 'Không tải được số liệu tổng quan.')}
          action={<Button size="small" onClick={() => summaryQuery.refetch()}>Thử lại</Button>} />
      ) : summary && <>
      <Row gutter={[16, 16]} style={{ marginBottom: 24 }}>
        <Col xs={24} sm={12} lg={8}>
          <Card className="app-card app-stat-card">
            <Statistic
              title="Tổng số thiết bị"
              value={summary?.totalDevices ?? 0}
              prefix={<MedicineBoxOutlined style={{ color: brand.primary }} />}
            />
            <Link className="dashboard-metric-link" to="/devices">Xem danh sách <ArrowRightOutlined /></Link>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={8}>
          <Card className="app-card app-stat-card">
            <Statistic
              title="Đến hạn kiểm định trong 90 ngày (gồm quá hạn)"
              value={summary?.expiringInspectionCount ?? 0}
              prefix={<AlertOutlined style={{ color: brand.warning }} />}
            />
            <Link className="dashboard-metric-link" to={inspectionUrl}>Xem thiết bị đến hạn <ArrowRightOutlined /></Link>
          </Card>
        </Col>
        {(canResolve || showReports) && (
          <Col xs={24} sm={12} lg={8}>
            <Card className="app-card app-stat-card">
              <Statistic title="Sự cố chờ xử lý" value={pendingQuery.data ?? '—'}
                loading={pendingQuery.isLoading} prefix={<AlertOutlined style={{ color: brand.warning }} />} />
              <Link className="dashboard-metric-link" to={pendingUrl}>Xem yêu cầu chờ xử lý <ArrowRightOutlined /></Link>
            </Card>
          </Col>
        )}
      </Row>
      <Row gutter={[16, 16]}>
        <Col xs={24} lg={12}>
          <Card className="app-card" title="Theo trạng thái">
            <ResponsiveContainer width="100%" height={340}>
              <PieChart margin={{ top: 8, right: 8, left: 8, bottom: 8 }}>
                <Pie
                  data={statusRows}
                  dataKey="value"
                  nameKey="label"
                  outerRadius={100}
                  innerRadius={48}
                  paddingAngle={1}
                  labelLine={false}
                  label={({ percent, value }) =>
                    percent != null && percent >= 0.08 ? String(value) : ''
                  }
                >
                  {statusRows.map((row, i) => (
                    <Cell key={`${row.label}-${i}`} fill={statusColors[i]} />
                  ))}
                </Pie>
                <Tooltip
                  formatter={(value: number, _name, item) => {
                    const label = (item?.payload as { label?: string } | undefined)?.label ?? '';
                    return [`${value}`, label];
                  }}
                />
                <Legend
                  layout="horizontal"
                  verticalAlign="bottom"
                  wrapperStyle={{ paddingTop: 12, fontSize: 12 }}
                  formatter={(value) => {
                    const row = statusRows.find((x) => x.label === value);
                    return row ? `${value}: ${row.value}` : value;
                  }}
                />
              </PieChart>
            </ResponsiveContainer>
          </Card>
        </Col>
        <Col xs={24} lg={12}>
          <Card className="app-card" title="Theo loại thiết bị">
            <ResponsiveContainer width="100%" height={340}>
              <BarChart data={typeRows} margin={{ top: 8, right: 8, left: 0, bottom: 72 }}>
                <XAxis
                  dataKey="label"
                  interval={0}
                  angle={-35}
                  textAnchor="end"
                  height={80}
                  tick={{ fontSize: 11 }}
                  tickFormatter={(v: string) => (v && v.length > 18 ? `${v.slice(0, 16)}…` : v)}
                />
                <YAxis allowDecimals={false} width={44} />
                <Tooltip />
                <Bar dataKey="value" name="Số lượng" minPointSize={8} radius={[6, 6, 0, 0]}>
                  {typeRows.map((row, i) => (
                    <Cell key={`${row.label}-${i}`} fill={typeColors[i]} />
                  ))}
                </Bar>
              </BarChart>
            </ResponsiveContainer>
          </Card>
        </Col>
      </Row>
      {showReports && <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
        <Col xs={24}>
          <Card className="app-card" title="Theo đơn vị (số lượng & giá trị tài sản)">
            <Table
              size="small"
              pagination={false}
              rowKey={(r) => String(r.organizationId ?? r.label)}
              dataSource={summary?.byOrganization ?? []}
              style={{ marginBottom: 16 }}
              columns={[
                { title: 'Đơn vị', dataIndex: 'label',
                  render: (label: string, row) => row.organizationId != null
                    ? <Link to={`/devices?organizationId=${row.organizationId}`}>{label}</Link> : label },
                { title: 'Số thiết bị', dataIndex: 'deviceCount', width: 120 },
                {
                  title: 'Giá trị tài sản (VNĐ)',
                  dataIndex: 'totalAssetValue',
                  render: (v: number) => (v != null ? Number(v).toLocaleString('vi-VN') : ''),
                },
              ]}
            />
            <ResponsiveContainer width="100%" height={280}>
              <BarChart data={summary?.byOrganization ?? []} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
                <XAxis dataKey="label" tick={{ fontSize: 11 }} interval={0} angle={-20} textAnchor="end" height={70} />
                <YAxis yAxisId="count" allowDecimals={false} width={40} />
                <YAxis yAxisId="value" orientation="right" width={56} tickFormatter={(v) => `${Math.round(v / 1e6)}M`} />
                <Tooltip
                  formatter={(value: number, name: string) =>
                    name === 'Giá trị' ? `${Number(value).toLocaleString('vi-VN')} VNĐ` : value
                  }
                />
                <Legend />
                <Bar yAxisId="count" dataKey="deviceCount" name="Số thiết bị" fill={MEASURE_COLORS.count} radius={[4, 4, 0, 0]} />
                <Bar yAxisId="value" dataKey="totalAssetValue" name="Giá trị" fill={MEASURE_COLORS.value} radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </Card>
        </Col>
      </Row>}
      </>}
      </section>
    </div>
  );
}
