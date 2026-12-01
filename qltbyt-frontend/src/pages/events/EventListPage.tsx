import { Button, Card, Col, DatePicker, Form, Input, Row, Select, Space, Table, Tag, message } from 'antd';
import {
  DownloadOutlined,
  TagsOutlined,
} from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dayjs, { type Dayjs } from 'dayjs';
import { Link } from 'react-router-dom';
import { useState } from 'react';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, PagedResult } from '@/types/api';
import type { EventListItem } from '@/types/events';
import { PageHeader } from '@/components/PageHeader';
import { LoadingCenter } from '@/components/LoadingCenter';
import { useAuthStore } from '@/store/authStore';
import { ResolveEventModal } from '@/components/ResolveEventModal';
import { EventKeywordsModal } from '@/components/EventKeywordsModal';

const EVENT_TYPES = [
  { value: 1, label: 'Báo hỏng' },
  { value: 2, label: 'Đề nghị kiểm tra' },
  { value: 3, label: 'Yêu cầu khác' },
  { value: 4, label: 'Chuyển giao thiết bị' },
];

type EventFilterForm = {
  deviceCode?: string;
  deviceName?: string;
  typeId?: number;
  content?: string;
  statusId?: number;
  eventRange?: [Dayjs, Dayjs];
};

type AppliedEventFilters = {
  deviceCode?: string;
  deviceName?: string;
  typeId?: number;
  content?: string;
  statusId?: number;
  fromDate?: string;
  toDate?: string;
};

const EMPTY_FILTERS: AppliedEventFilters = {};

async function downloadFile(path: string, filename: string) {
  const res = await axiosClient.get(path, { responseType: 'blob' });
  const url = window.URL.createObjectURL(new Blob([res.data]));
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  window.URL.revokeObjectURL(url);
}

export function EventListPage() {
  const user = useAuthStore((s) => s.user);
  const canResolve = user?.role === 'Admin' || user?.role === 'Technician';
  const queryClient = useQueryClient();
  const [form] = Form.useForm();
  const [resolveEvent, setResolveEvent] = useState<EventListItem | null>(null);
  const [keywordsOpen, setKeywordsOpen] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [page, setPage] = useState(1);
  const [applied, setApplied] = useState<AppliedEventFilters>(EMPTY_FILTERS);
  const pageSize = 20;

  const eventsQuery = useQuery({
    queryKey: ['events', applied, page],
    queryFn: async () => {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: String(pageSize),
      });
      if (applied.deviceCode) params.set('deviceCode', applied.deviceCode);
      if (applied.deviceName) params.set('deviceName', applied.deviceName);
      if (applied.typeId) params.set('typeId', String(applied.typeId));
      if (applied.content) params.set('content', applied.content);
      if (applied.statusId) params.set('statusId', String(applied.statusId));
      if (applied.fromDate) params.set('fromDate', applied.fromDate);
      if (applied.toDate) params.set('toDate', applied.toDate);
      const res = await axiosClient.get<ApiResponse<PagedResult<EventListItem>>>(
        `/api/events?${params}`,
      );
      return res.data.data!;
    },
  });

  const applyFilters = (values: EventFilterForm) => {
    const range = values.eventRange;
    setPage(1);
    setApplied({
      deviceCode: values.deviceCode?.trim() || undefined,
      deviceName: values.deviceName?.trim() || undefined,
      typeId: values.typeId,
      content: values.content?.trim() || undefined,
      statusId: values.statusId,
      fromDate: range?.[0]?.format('YYYY-MM-DD'),
      toDate: range?.[1]?.format('YYYY-MM-DD'),
    });
  };

  const clearFilters = () => {
    form.resetFields();
    setPage(1);
    setApplied(EMPTY_FILTERS);
  };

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
      queryClient.invalidateQueries({ queryKey: ['events'] });
    },
    onError: () => message.error('Xử lý thất bại'),
  });

  const handleExport = async () => {
    setExporting(true);
    try {
      await downloadFile('/api/reports/events/export', 'Su-co-yeu-cau.xlsx');
      message.success('Đã xuất Excel sự cố');
    } catch {
      message.error('Xuất Excel thất bại');
    } finally {
      setExporting(false);
    }
  };

  const data = eventsQuery.data;

  return (
    <div>
      <PageHeader
        title="Sự cố & yêu cầu"
        subtitle="Theo dõi báo hỏng và xử lý"
        extra={
          <Space wrap>
            {canResolve && (
              <Button icon={<TagsOutlined />} onClick={() => setKeywordsOpen(true)}>
                Từ khóa sự cố
              </Button>
            )}
            <Button
              type="primary"
              icon={<DownloadOutlined />}
              loading={exporting}
              onClick={handleExport}
            >
              Xuất Excel
            </Button>
          </Space>
        }
      />
      <Card className="app-card">
        <Form
          form={form}
          layout="vertical"
          style={{ marginBottom: 8 }}
          onFinish={applyFilters}
        >
          <Row gutter={[16, 0]} align="bottom">
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="deviceCode" label="Mã TB">
                <Input allowClear placeholder="Mã hoặc ID thiết bị" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="deviceName" label="Tên thiết bị">
                <Input allowClear placeholder="Tên thiết bị" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="typeId" label="Loại">
                <Select allowClear placeholder="Tất cả loại" options={EVENT_TYPES} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="content" label="Nội dung">
                <Input allowClear placeholder="Nội dung sự cố" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="eventRange" label="Thời gian">
                <DatePicker.RangePicker
                  format="DD/MM/YYYY"
                  style={{ width: '100%' }}
                  placeholder={['Từ ngày', 'Đến ngày']}
                />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item name="statusId" label="Trạng thái">
                <Select
                  allowClear
                  placeholder="Tất cả trạng thái"
                  options={[
                    { value: 1, label: 'Chờ xử lý' },
                    { value: 2, label: 'Đã xử lý' },
                  ]}
                />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} lg={8} xl={6}>
              <Form.Item>
                <Space>
                  <Button type="primary" htmlType="submit" loading={eventsQuery.isFetching}>
                    Áp dụng lọc
                  </Button>
                  <Button htmlType="button" onClick={clearFilters}>
                    Xóa lọc
                  </Button>
                </Space>
              </Form.Item>
            </Col>
          </Row>
        </Form>
        {eventsQuery.isLoading ? (
          <LoadingCenter />
        ) : (
          <Table
            rowKey="id"
            size="middle"
            dataSource={data?.items ?? []}
            scroll={{ x: 900, y: 520 }}
            pagination={{
              current: page,
              pageSize,
              total: data?.totalCount ?? 0,
              showSizeChanger: false,
              showTotal: (total) => `Tổng ${total} bản ghi`,
              onChange: (p) => setPage(p),
            }}
            columns={[
              {
                title: 'Mã TB',
                width: 110,
                fixed: 'left',
                render: (_, r) => (
                  <Link to={`/devices/${r.deviceId}`}>{r.deviceCode || r.deviceId}</Link>
                ),
              },
              {
                title: 'Tên thiết bị',
                dataIndex: 'deviceName',
                width: 180,
                ellipsis: true,
              },
              { title: 'Loại', dataIndex: 'typeName', width: 100, ellipsis: true },
              {
                title: 'Nội dung',
                dataIndex: 'content',
                ellipsis: true,
                width: 220,
              },
              {
                title: 'Nội dung xử lý',
                dataIndex: 'resolutionContent',
                ellipsis: true,
                width: 200,
                render: (value?: string) => value || '—',
              },
              {
                title: 'Thời gian',
                width: 130,
                render: (_, r) =>
                  r.eventDateTime ? dayjs(r.eventDateTime).format('DD/MM/YYYY HH:mm') : '—',
              },
              {
                title: 'Trạng thái',
                width: 100,
                render: (_, r) => (
                  <Tag color={r.statusId === 2 ? 'green' : 'orange'}>{r.statusName}</Tag>
                ),
              },
              {
                title: '',
                width: 90,
                fixed: 'right',
                render: (_, r) =>
                  canResolve && r.statusId === 1 ? (
                    <Button size="small" type="link" onClick={() => setResolveEvent(r)}>
                      Xử lý
                    </Button>
                  ) : null,
              },
            ]}
          />
        )}
      </Card>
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
      <EventKeywordsModal open={keywordsOpen} onClose={() => setKeywordsOpen(false)} />
    </div>
  );
}
