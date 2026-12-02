import { Alert, Descriptions, Modal, Table } from 'antd';
import type { TableColumnsType } from 'antd';

export type ExcelImportReport = {
  headers: string[];
  rows: ExcelImportRow[];
  fileError?: string | null;
};

type ExcelImportRow = {
  rowNumber: number;
  values: string[];
  issues: { column: string; message: string; fix: string }[];
};

const columns: TableColumnsType<ExcelImportRow> = [
  { title: 'Dòng Excel', dataIndex: 'rowNumber', width: 105 },
  { title: 'Mã thiết bị', render: (_, row) => row.values[0] || '—', width: 160 },
  { title: 'Tên thiết bị', render: (_, row) => row.values[1] || '—', width: 200 },
  {
    title: 'Lỗi và cách sửa',
    render: (_, row) => row.issues.length ? (
      <ul style={{ margin: 0, paddingInlineStart: 20 }}>
        {row.issues.map((issue) => (
          <li key={`${issue.column}:${issue.message}`}>
            <strong>{issue.column}</strong> · {issue.message}
            <br />Cách sửa · {issue.fix}
          </li>
        ))}
      </ul>
    ) : '—',
  },
];

export function ExcelImportReportModal({ report, title, onClose }: {
  report: ExcelImportReport;
  title: string;
  onClose: () => void;
}) {
  const errorCount = report.rows.filter((row) => row.issues.length > 0).length;
  return (
    <Modal open title={title} onCancel={onClose} onOk={onClose}
      okText="Đóng" cancelButtonProps={{ style: { display: 'none' } }} width={1050}>
      <Alert type="error" showIcon style={{ marginBottom: 16 }}
        message={report.fileError || `${errorCount}/${report.rows.length} dòng có lỗi.`}
        description="Chưa nhập bản ghi nào. Sửa tệp Excel theo hướng dẫn rồi tải lên lại." />
      {report.rows.length > 0 && (
        <Table columns={columns.map((column, index) => ({
          ...column,
          title: index === 1 || index === 2 ? report.headers[index - 1] || column.title : column.title,
          onCell: (row) => row.issues.length ? { style: { backgroundColor: '#fff1f0', color: '#820014' } } : {},
        }))}
          dataSource={report.rows} rowKey="rowNumber" size="small" scroll={{ x: 780 }}
          pagination={{
            defaultPageSize: 10,
            pageSizeOptions: [5, 10, 20, 50],
            showSizeChanger: true,
            showTotal: (total, [start, end]) => `${start}–${end} / ${total} bản ghi`,
          }}
          onRow={(row) => row.issues.length ? { style: { backgroundColor: '#fff1f0' } } : {}}
          expandable={{
            expandedRowRender: (row) => (
              <Descriptions size="small" column={{ xs: 1, sm: 2 }} bordered
                items={report.headers.flatMap((label, index) => row.values[index]
                  ? [{ key: index, label: label || `Cột ${index + 1}`, children: row.values[index] }]
                  : [])} />
            ),
          }}
        />
      )}
    </Modal>
  );
}
