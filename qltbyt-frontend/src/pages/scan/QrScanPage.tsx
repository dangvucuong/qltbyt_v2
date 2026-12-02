import { Alert, Button, Card, Input, Space, Typography, message } from 'antd';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, DeviceListItem, PagedResult } from '@/types/api';
import { PageHeader } from '@/components/PageHeader';

type QrDetector = {
  detect: (source: HTMLVideoElement) => Promise<Array<{ rawValue?: string }>>;
};

function cameraErrorMessage(error: unknown): string {
  switch (error instanceof DOMException ? error.name : undefined) {
    case 'NotAllowedError':
    case 'SecurityError':
      return 'Camera bị từ chối hoặc bị chặn. Hãy cho phép camera cho trang này trong cài đặt trình duyệt rồi tải lại.';
    case 'NotFoundError':
    case 'OverconstrainedError':
      return 'Không tìm thấy camera phù hợp. Hãy kiểm tra camera của thiết bị.';
    case 'NotReadableError':
    case 'AbortError':
      return 'Camera không khởi động được. Hãy đóng ứng dụng khác đang dùng camera rồi tải lại.';
    default:
      return 'Không mở được camera. Hãy kiểm tra cài đặt camera rồi tải lại.';
  }
}

export function QrScanPage() {
  const navigate = useNavigate();
  const videoRef = useRef<HTMLVideoElement>(null);
  const [manual, setManual] = useState('');
  const [cameraOk, setCameraOk] = useState(false);
  const [cameraError, setCameraError] = useState<string | null>(null);
  const scanningRef = useRef(false);

  const goToDevice = useCallback(
    async (code: string) => {
      const trimmed = code.trim();
      if (!trimmed) return;
      try {
        const q = new URLSearchParams({ page: '1', pageSize: '5', search: trimmed });
        const res = await axiosClient.get<ApiResponse<PagedResult<DeviceListItem>>>(
          `/api/devices?${q}`,
        );
        const items = res.data.data?.items ?? [];
        if (items.length === 1) {
          navigate(`/devices/${items[0].id}`);
          return;
        }
        if (items.length > 1) {
          navigate(`/devices?search=${encodeURIComponent(trimmed)}`);
          return;
        }
        message.warning('Không tìm thấy thiết bị với mã quét');
      } catch {
        message.error('Tra cứu thiết bị thất bại');
      }
    },
    [navigate],
  );

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    let cancelled = false;
    let stream: MediaStream | null = null;
    let timer: ReturnType<typeof setInterval> | null = null;

    const start = async () => {
      if (!window.isSecureContext) {
        setCameraError(window.location.protocol === 'http:'
          ? 'Bạn đang mở trang qua HTTP. Hãy dùng đường dẫn HTTPS của máy chủ để quét QR bằng camera.'
          : 'Trang này không có kết nối an toàn để mở camera. Hãy mở trực tiếp đường dẫn HTTPS của máy chủ.');
        return;
      }
      if (!navigator.mediaDevices?.getUserMedia) {
        setCameraError('Trình duyệt hiện tại không hỗ trợ truy cập camera từ trang web.');
        return;
      }
      const Detector = (window as Window & {
        BarcodeDetector?: new (options: { formats: string[] }) => QrDetector;
      }).BarcodeDetector;
      let detector: QrDetector;
      try {
        if (!Detector) {
          setCameraError('Trình duyệt hiện tại không hỗ trợ quét QR tự động.');
          return;
        }
        detector = new Detector({ formats: ['qr_code'] });
      } catch {
        setCameraError('Trình duyệt hiện tại không khởi tạo được bộ quét mã QR.');
        return;
      }
      try {
        stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: 'environment' },
        });
        if (cancelled) {
          stream.getTracks().forEach(track => track.stop());
          return;
        }
        video.srcObject = stream;
        await video.play();
        if (cancelled) return;
        setCameraOk(true);
        timer = setInterval(async () => {
          if (scanningRef.current || video.readyState < 2) return;
          try {
            const codes = await detector.detect(video);
            const raw = codes[0]?.rawValue;
            if (raw) {
              scanningRef.current = true;
              await goToDevice(raw);
            }
          } catch {
            /* ignore frame errors */
          }
        }, 800);
      } catch (error) {
        if (cancelled) return;
        stream?.getTracks().forEach(track => track.stop());
        video.srcObject = null;
        setCameraError(cameraErrorMessage(error));
      }
    };

    start();
    return () => {
      cancelled = true;
      if (timer) clearInterval(timer);
      if (stream) stream.getTracks().forEach((t) => t.stop());
      video.srcObject = null;
    };
  }, [goToDevice]);

  return (
    <div>
      <PageHeader title="Quét QR thiết bị" subtitle="Mở thiết bị từ mã QR hoặc mã in trên tem" />
      <Card className="app-card" style={{ maxWidth: 560 }}>
        {cameraError && <Alert type="info" showIcon message={cameraError} style={{ marginBottom: 16 }} />}
        <video
          ref={videoRef}
          hidden={!cameraOk}
          style={{ width: '100%', borderRadius: 8, background: '#000', marginBottom: 16 }}
          muted
          playsInline
        />
        <Typography.Paragraph type="secondary">
          Nhập mã QR / mã thiết bị nếu không dùng camera:
        </Typography.Paragraph>
        <Space.Compact style={{ width: '100%' }}>
          <Input
            value={manual}
            onChange={(e) => setManual(e.target.value)}
            placeholder="VD: QR-TB-DEMO-001"
            onPressEnter={() => goToDevice(manual)}
          />
          <Button type="primary" onClick={() => goToDevice(manual)}>Tra cứu</Button>
        </Space.Compact>
      </Card>
    </div>
  );
}
