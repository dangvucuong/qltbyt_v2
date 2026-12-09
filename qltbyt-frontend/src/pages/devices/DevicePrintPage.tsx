import { Button, Empty } from 'antd';
import { hasPermission } from '@/utils/permissions';
import { RollbackOutlined } from '@ant-design/icons';
import { lazy, Suspense, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { LoadingCenter } from '@/components/LoadingCenter';
import { PageHeader } from '@/components/PageHeader';
import { fetchPrintPdf, isPrintKind, PRINT_TITLES, printPath } from '@/utils/openPrintHtml';
import axiosClient from '@/api/axiosClient';
import { useAuthStore } from '@/store/authStore';
import { userMessage } from '@/utils/userMessage';

const PrintSigningPanel = lazy(() => import('./PrintSigningPanel').then(module => ({
  default: module.PrintSigningPanel,
})));

/** Xem phiếu PDF toàn trang. Chỗ gắn ký số sẽ nằm trên trang này. */
export function DevicePrintPage() {
  const { id, kind: kindParam, fileId } = useParams();
  const deviceId = Number(id);
  const kind = isPrintKind(kindParam) ? kindParam : null;
  const [pdfUrl, setPdfUrl] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [fileName, setFileName] = useState<string | null>(null);
  const user = useAuthStore((state) => state.user);
  const canMaintain = hasPermission(user, 'digital_signing.preview', user?.role === 'Admin' || user?.role === 'Technician');
  const canSign = hasPermission(user, 'digital_signing.use', canMaintain);

  useEffect(() => {
    if ((!kind && !(fileId && canMaintain && /^\d+$/.test(fileId))) || !Number.isFinite(deviceId) || deviceId <= 0) {
      setError('Không tìm thấy phiếu');
      return;
    }

    let objectUrl: string | null = null;
    let cancelled = false;
    setPdfUrl(null);
    setSessionId(null);
    setFileName(null);
    setError(null);

    (async () => {
      try {
        let blob: Blob;
        if (canMaintain) {
          const source = fileId ? `files/${fileId}` : kind;
          const { data } = await axiosClient.post<{ sessionId: string | null; pdfBase64: string; fileName?: string }>(
            `/api/devices/${deviceId}/print-signing/preview/${source}`,
          );
          const bytes = Uint8Array.from(atob(data.pdfBase64), (character) => character.charCodeAt(0));
          blob = new Blob([bytes], { type: 'application/pdf' });
          if (!cancelled) {
            setSessionId(data.sessionId);
            setFileName(data.fileName ?? null);
          }
        } else {
          if (!kind) return;
          blob = await fetchPrintPdf(printPath(deviceId, kind));
        }
        objectUrl = URL.createObjectURL(blob);
        if (cancelled) {
          URL.revokeObjectURL(objectUrl);
          return;
        }
        setPdfUrl(objectUrl);
      } catch (e) {
        if (!cancelled) setError(userMessage(e, fileId ? 'Không mở được tài liệu PDF.' : 'Không tạo được file PDF.'));
      }
    })();

    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [deviceId, kind, fileId, canMaintain]);

  const title = fileName ?? (kind ? PRINT_TITLES[kind] : 'Ký số tài liệu');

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
      <div className="device-print-frame" style={sessionId ? { overflow: 'auto' } : undefined}>
        {error && (
          <div className="device-print-state">
            <Empty description={error} />
          </div>
        )}
        {!error && !pdfUrl && <LoadingCenter />}
        {!error && pdfUrl && (
          sessionId && canSign ? (
            <Suspense fallback={<LoadingCenter />}>
              <PrintSigningPanel key={sessionId} deviceId={deviceId} sessionId={sessionId} pdfUrl={pdfUrl} />
            </Suspense>
          ) : <iframe title={title} src={pdfUrl} className="device-print-iframe" />
        )}
      </div>
    </div>
  );
}
