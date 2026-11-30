import { Button, Empty } from 'antd';
import { RollbackOutlined } from '@ant-design/icons';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { LoadingCenter } from '@/components/LoadingCenter';
import { PageHeader } from '@/components/PageHeader';
import { fetchPrintPdf, isPrintKind, PRINT_TITLES, printPath } from '@/utils/openPrintHtml';

/** Xem phiếu PDF toàn trang. Chỗ gắn ký số sẽ nằm trên trang này. */
export function DevicePrintPage() {
  const { id, kind: kindParam } = useParams();
  const deviceId = Number(id);
  const kind = isPrintKind(kindParam) ? kindParam : null;
  const [pdfUrl, setPdfUrl] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!kind || !Number.isFinite(deviceId) || deviceId <= 0) {
      setError('Không tìm thấy phiếu');
      return;
    }

    let objectUrl: string | null = null;
    let cancelled = false;
    setPdfUrl(null);
    setError(null);

    (async () => {
      try {
        const blob = await fetchPrintPdf(printPath(deviceId, kind));
        objectUrl = URL.createObjectURL(blob);
        if (cancelled) {
          URL.revokeObjectURL(objectUrl);
          return;
        }
        setPdfUrl(objectUrl);
      } catch {
        if (!cancelled) setError('Không tạo được file PDF');
      }
    })();

    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [deviceId, kind]);

  const title = kind ? PRINT_TITLES[kind] : 'Phiếu in';

  return (
    <div className="device-print-page">
      <PageHeader
        title={title}
        crumbs={[
          { title: 'Thiết bị', href: '/devices' },
          { title: Number.isFinite(deviceId) ? String(deviceId) : 'Chi tiết', href: `/devices/${deviceId}` },
          { title },
        ]}
        extra={
          <Link to={`/devices/${deviceId}`}>
            <Button icon={<RollbackOutlined />}>Quay lại thiết bị</Button>
          </Link>
        }
      />
      <div className="device-print-frame">
        {error && (
          <div className="device-print-state">
            <Empty description={error} />
          </div>
        )}
        {!error && !pdfUrl && <LoadingCenter />}
        {!error && pdfUrl && (
          <iframe title={title} src={pdfUrl} className="device-print-iframe" />
        )}
      </div>
    </div>
  );
}
