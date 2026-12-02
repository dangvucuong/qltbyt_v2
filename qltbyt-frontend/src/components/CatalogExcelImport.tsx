import { UploadOutlined } from '@ant-design/icons';
import { useMutation } from '@tanstack/react-query';
import { Button, Upload, message } from 'antd';
import { isAxiosError } from 'axios';
import { useState } from 'react';
import { ExcelImportReportModal, type ExcelImportReport } from './ExcelImportReportModal';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse } from '@/types/api';
import { userMessage } from '@/utils/userMessage';

export function CatalogExcelImport({ endpoint, label, onImported }: {
  endpoint: string;
  label: string;
  onImported: () => void;
}) {
  const [report, setReport] = useState<ExcelImportReport | null>(null);
  const mutation = useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData();
      form.append('file', file);
      const response = await axiosClient.post<ApiResponse<{ imported: number }>>(endpoint, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      return response.data.data?.imported ?? 0;
    },
    onSuccess: (count) => {
      message.success(`Đã nhập ${count} dòng từ Excel.`);
      onImported();
    },
    onError: (error) => {
      if (isAxiosError<ApiResponse<ExcelImportReport>>(error)) {
        const data = error.response?.data?.data;
        if (data && Array.isArray(data.rows) && Array.isArray(data.headers)) {
          setReport(data);
          return;
        }
      }
      message.error(userMessage(error, 'Không nhập được tệp Excel.'));
    },
  });

  return (
    <>
      <Upload accept=".xlsx" showUploadList={false} disabled={mutation.isPending}
        beforeUpload={(file) => {
          mutation.mutate(file);
          return Upload.LIST_IGNORE;
        }}
      >
        <Button icon={<UploadOutlined />} loading={mutation.isPending}>Nhập Excel {label}</Button>
      </Upload>
      {report && <ExcelImportReportModal title={`Kiểm tra tệp nhập ${label}`} report={report}
        onClose={() => setReport(null)} />}
    </>
  );
}
