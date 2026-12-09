import {
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Statistic,
  Tag,
  Table,
  Tabs,
  message,
} from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import dayjs, { type Dayjs } from 'dayjs';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';
import { PageHeader } from '@/components/PageHeader';
import { CatalogExcelImport } from '@/components/CatalogExcelImport';
import { useAuthStore } from '@/store/authStore';
import { hasPermission } from '@/utils/permissions';
import { LoadingCenter } from '@/components/LoadingCenter';
import { userMessage } from '@/utils/userMessage';

type Commodity = { id: number; code?: string; name?: string; activeIngredient?: string; stockOnHand: number };
type Batch = { id: number; batchCode?: string };
type StockImport = {
  id: number;
  commodityId: number;
  commodityName?: string;
  batchId?: number;
  batchCode?: string;
  quantity?: number;
  stockBalance?: number;
  expiryDate?: string;
};
type StockExport = { id: number; importId: number; quantity?: number; note?: string; createdAt?: string };
type WarehouseReport = {
  totalCommodities: number;
  totalStockUnits: number;
  importLines: number;
  exportLines: number;
};

type ImportValues = { commodityId: number; batchId?: number; quantity: number; expiryDate?: Dayjs };
type ExportValues = { importId: number; quantity: number; note?: string };

function expiryLabel(value?: string) {
  const date = value ? dayjs(value) : null;
  return date?.isValid() ? date.format('DD/MM/YYYY') : 'Chưa ghi hạn';
}

export function WarehousePage() {
  const user = useAuthStore((state) => state.user);
  const can = (action: string) => hasPermission(user, `warehouse.${action}`, true);
  const queryClient = useQueryClient();
  const [commodityOpen, setCommodityOpen] = useState(false);
  const [batchOpen, setBatchOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [exportOpen, setExportOpen] = useState(false);
  const [commodityForm] = Form.useForm();
  const [batchForm] = Form.useForm();
  const [importForm] = Form.useForm<ImportValues>();
  const [exportForm] = Form.useForm<ExportValues>();
  const exportImportId = Form.useWatch('importId', exportForm);
  const exportQuantity = Form.useWatch('quantity', exportForm);

  const commoditiesQuery = useQuery({
    queryKey: ['warehouse-commodities'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<Commodity[]>>('/api/warehouse/commodities');
      return res.data.data ?? [];
    },
  });

  const batchesQuery = useQuery({
    queryKey: ['warehouse-batches'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<Batch[]>>('/api/warehouse/batches');
      return res.data.data ?? [];
    },
  });

  const importsQuery = useQuery({
    queryKey: ['warehouse-imports'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<StockImport[]>>('/api/warehouse/imports');
      return res.data.data ?? [];
    },
  });

  const exportsQuery = useQuery({
    queryKey: ['warehouse-exports'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<StockExport[]>>('/api/warehouse/exports');
      return res.data.data ?? [];
    },
  });

  const reportQuery = useQuery({
    enabled: can('report_read'),
    queryKey: ['warehouse-report'],
    queryFn: async () => {
      const res = await axiosClient.get<ApiResponse<WarehouseReport>>('/api/warehouse/report');
      return res.data.data!;
    },
  });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['warehouse-commodities'] });
    queryClient.invalidateQueries({ queryKey: ['warehouse-imports'] });
    queryClient.invalidateQueries({ queryKey: ['warehouse-exports'] });
    queryClient.invalidateQueries({ queryKey: ['warehouse-report'] });
  };

  const createCommodity = useMutation({
    mutationFn: async (values: { code: string; name: string; activeIngredient?: string }) =>
      axiosClient.post('/api/warehouse/commodities', values),
    onSuccess: () => {
      message.success('Thêm hàng hóa thành công');
      setCommodityOpen(false);
      commodityForm.resetFields();
      invalidate();
    },
    onError: error => message.error(userMessage(error, 'Không thêm được hàng hóa.')),
  });

  const createBatch = useMutation({
    mutationFn: async (values: { batchCode: string }) =>
      axiosClient.post('/api/warehouse/batches', values),
    onSuccess: () => {
      message.success('Thêm lô hàng thành công');
      setBatchOpen(false);
      batchForm.resetFields();
      queryClient.invalidateQueries({ queryKey: ['warehouse-batches'] });
    },
    onError: error => message.error(userMessage(error, 'Không thêm được lô hàng.')),
  });

  const importStock = useMutation({
    mutationFn: async ({ expiryDate, ...values }: ImportValues) =>
      axiosClient.post('/api/warehouse/imports', { ...values, expiryDate: expiryDate?.format('YYYY-MM-DD') }),
    onSuccess: () => {
      message.success('Nhập kho thành công');
      setImportOpen(false);
      importForm.resetFields();
      invalidate();
    },
    onError: error => message.error(userMessage(error, 'Không lưu được phiếu nhập kho.')),
  });

  const exportStock = useMutation({
    mutationFn: async (values: ExportValues) =>
      axiosClient.post('/api/warehouse/exports', values),
    onSuccess: () => {
      message.success('Xuất kho thành công');
      setExportOpen(false);
      exportForm.resetFields();
      invalidate();
    },
    onError: error => {
      message.error(userMessage(error, 'Không lưu được phiếu xuất kho.'));
      void importsQuery.refetch();
    },
  });

  if (commoditiesQuery.isLoading || reportQuery.isLoading) return <LoadingCenter />;
  const commodities = commoditiesQuery.data ?? [];
  const batches = batchesQuery.data ?? [];
  const imports = importsQuery.data ?? [];
  const availableImports = imports.filter(i => (i.stockBalance ?? 0) > 0);
  const selectedImport = imports.find(i => i.id === exportImportId);
  const selectedBalance = selectedImport?.stockBalance ?? 0;
  const exceedsStock = selectedImport != null && exportQuantity != null && exportQuantity > selectedBalance;
  const failedQueries = [commoditiesQuery, batchesQuery, importsQuery, exportsQuery, reportQuery]
    .filter(query => query.isError);

  return (
    <div>
      <PageHeader title="Kho TVT / thuốc" subtitle="Nhập xuất lô hàng và tồn kho"
        extra={can('import_catalog') && <CatalogExcelImport endpoint="/api/warehouse/commodities/import" label="vật tư" onImported={invalidate} />} />
      {failedQueries.length > 0 && <Alert className="workflow-notice" showIcon type="error"
        message={userMessage(failedQueries[0].error, 'Không tải được một phần dữ liệu kho.')}
        action={<Button size="small" onClick={() => failedQueries.forEach(query => void query.refetch())}>Thử lại</Button>} />}
      <Row gutter={[16, 16]}>
        <Col xs={24} sm={12} lg={6}>
          <Card className="app-card">
            <Statistic title="Mặt hàng" value={reportQuery.data?.totalCommodities ?? '—'} />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card className="app-card">
            <Statistic title="Tồn kho (đơn vị)" value={reportQuery.data?.totalStockUnits ?? '—'} />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card className="app-card">
            <Statistic title="Dòng nhập" value={reportQuery.data?.importLines ?? '—'} />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card className="app-card">
            <Statistic title="Dòng xuất" value={reportQuery.data?.exportLines ?? '—'} />
          </Card>
        </Col>
      </Row>

      <Card className="app-card" style={{ marginTop: 16 }}>
        <Tabs
          items={[
            {
              key: 'commodities',
              label: 'Hàng hóa',
              children: (
                <>
                  <Button disabled={!can('manage')} type="primary" icon={<PlusOutlined />} onClick={() => setCommodityOpen(true)}>
                    Thêm hàng hóa
                  </Button>
                  <Table
                    style={{ marginTop: 12 }}
                    rowKey="id"
                    dataSource={commodities}
                    columns={[
                      { title: 'Mã', dataIndex: 'code', width: 120 },
                      { title: 'Tên', dataIndex: 'name' },
                      { title: 'Hoạt chất', dataIndex: 'activeIngredient', ellipsis: true },
                      { title: 'Tồn', dataIndex: 'stockOnHand', width: 80 },
                    ]}
                    pagination={{ pageSize: 10 }}
                  />
                </>
              ),
            },
            {
              key: 'imports',
              label: 'Nhập kho',
              children: (
                <>
                  <Button disabled={!can('import_stock')} type="primary" icon={<PlusOutlined />} onClick={() => setImportOpen(true)}>
                    Nhập kho
                  </Button>
                  <Table
                    style={{ marginTop: 12 }}
                    rowKey="id"
                    dataSource={imports}
                    scroll={{ x: 620 }}
                    columns={[
                      { title: 'Hàng', dataIndex: 'commodityName' },
                      { title: 'Lô', dataIndex: 'batchCode', width: 120 },
                      { title: 'Hạn dùng', dataIndex: 'expiryDate', width: 145, render: (value?: string) => {
                        const expired = value && dayjs(value).isValid() && dayjs(value).isBefore(dayjs(), 'day');
                        return expired ? <Tag color="error">{expiryLabel(value)} · Hết hạn</Tag> : expiryLabel(value);
                      } },
                      { title: 'SL nhập', dataIndex: 'quantity', width: 90 },
                      { title: 'Tồn', dataIndex: 'stockBalance', width: 80 },
                    ]}
                    pagination={{ pageSize: 10 }}
                  />
                </>
              ),
            },
            {
              key: 'exports',
              label: 'Xuất kho',
              children: (
                <>
                  <Button type="primary" icon={<PlusOutlined />} disabled={!can('export_stock') || availableImports.length === 0}
                    onClick={() => setExportOpen(true)}>
                    Xuất kho
                  </Button>
                  {!importsQuery.isLoading && !importsQuery.isError && !availableImports.length
                    && <p>Không có dòng nhập nào còn tồn để xuất.</p>}
                  <Table
                    style={{ marginTop: 12 }}
                    rowKey="id"
                    loading={exportsQuery.isLoading}
                    dataSource={exportsQuery.data ?? []}
                    columns={[
                      { title: 'ID nhập', dataIndex: 'importId', width: 100 },
                      { title: 'SL xuất', dataIndex: 'quantity', width: 90 },
                      { title: 'Ghi chú', dataIndex: 'note', ellipsis: true },
                    ]}
                    pagination={{ pageSize: 10 }}
                  />
                </>
              ),
            },
          ]}
        />
      </Card>

      <Modal title="Thêm hàng hóa" open={commodityOpen} onCancel={() => setCommodityOpen(false)} onOk={() => commodityForm.submit()} confirmLoading={createCommodity.isPending}>
        <Form form={commodityForm} layout="vertical" onFinish={(v) => createCommodity.mutate(v)}>
          <Form.Item name="code" label="Mã hàng" rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="name" label="Tên hàng" rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="activeIngredient" label="Hoạt chất">
            <Input />
          </Form.Item>
        </Form>
      </Modal>

      <Modal title="Thêm lô" open={batchOpen} onCancel={() => setBatchOpen(false)} onOk={() => batchForm.submit()} confirmLoading={createBatch.isPending}>
        <Form form={batchForm} layout="vertical" onFinish={(v) => createBatch.mutate(v)}>
          <Form.Item name="batchCode" label="Mã lô" rules={[{ required: true }]}>
            <Input />
          </Form.Item>
        </Form>
      </Modal>

      <Modal title="Nhập kho" open={importOpen} okText="Xác nhận nhập" cancelText="Hủy"
        onCancel={() => setImportOpen(false)} onOk={() => importForm.submit()} confirmLoading={importStock.isPending}>
        <Form form={importForm} layout="vertical" onFinish={(v) => importStock.mutate(v)}>
          <Form.Item name="commodityId" label="Hàng hóa" rules={[{ required: true }]}>
            <Select
              options={commodities.map((c) => ({ value: c.id, label: `${c.code} - ${c.name}` }))}
            />
          </Form.Item>
          <Form.Item name="batchId" label="Lô hàng">
            <Select allowClear options={batches.map((b) => ({ value: b.id, label: b.batchCode }))} />
          </Form.Item>
          <Form.Item name="quantity" label="Số lượng" rules={[{ required: true }]}>
            <InputNumber min={1} precision={0} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="expiryDate" label="Hạn dùng (nếu có)">
            <DatePicker format="DD/MM/YYYY" className="workflow-full-width" />
          </Form.Item>
        </Form>
      </Modal>

      <Modal title="Xuất kho" open={exportOpen} okText="Xác nhận xuất" cancelText="Hủy"
        onCancel={() => setExportOpen(false)} onOk={() => exportForm.submit()} confirmLoading={exportStock.isPending}
        okButtonProps={{ disabled: exceedsStock }}>
        <Form form={exportForm} layout="vertical" onFinish={(v) => exportStock.mutate(v)}>
          <Form.Item name="importId" label="Hàng hóa và lô xuất" rules={[{ required: true }]}>
            <Select
              showSearch optionFilterProp="label" placeholder="Chọn dòng nhập còn hàng"
              options={availableImports.map(i => ({
                value: i.id,
                label: `${i.commodityName || 'Hàng hóa'} · Lô ${i.batchCode || '—'} · Tồn ${i.stockBalance} · ${expiryLabel(i.expiryDate)} · #${i.id}`,
              }))}
            />
          </Form.Item>
          <Form.Item name="quantity" label="Số lượng" dependencies={['importId']} rules={[
            { required: true },
            ({ getFieldValue }) => ({
              validator: (_, quantity?: number) => {
                const stock = availableImports.find(i => i.id === getFieldValue('importId'));
                return quantity != null && stock && quantity > (stock.stockBalance ?? 0)
                  ? Promise.reject(new Error('Số lượng xuất vượt tồn kho khả dụng.')) : Promise.resolve();
              },
            }),
          ]}>
            <InputNumber min={1} precision={0} style={{ width: '100%' }} />
          </Form.Item>
          {selectedImport && (
            <dl className="workflow-stock-summary">
              <div><dt>Mã lô</dt><dd>{selectedImport.batchCode || '—'}</dd></div>
              <div><dt>Hạn dùng</dt><dd>{expiryLabel(selectedImport.expiryDate)}</dd></div>
              <div><dt>Tồn khả dụng</dt><dd>{selectedBalance}</dd></div>
              <div><dt>Còn lại sau xuất</dt><dd>{exportQuantity != null && !exceedsStock ? selectedBalance - exportQuantity : '—'}</dd></div>
            </dl>
          )}
          {exceedsStock && <Alert showIcon type="error" message="Số lượng xuất vượt tồn kho khả dụng." />}
          <Form.Item name="note" label="Ghi chú">
            <Input />
          </Form.Item>
        </Form>
      </Modal>

      <Button disabled={!can('manage')} style={{ marginTop: 12 }} onClick={() => setBatchOpen(true)}>Thêm lô hàng</Button>
    </div>
  );
}
