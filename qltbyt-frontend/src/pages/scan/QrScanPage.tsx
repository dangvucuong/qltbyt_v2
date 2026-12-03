import { Alert, Button, Card, Input, Space, Typography, message } from 'antd';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import jsQR from 'jsqr';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, DeviceListItem, PagedResult } from '@/types/api';
import { PageHeader } from '@/components/PageHeader';

type QrDetector = {
  detect: (source: HTMLVideoElement) => Promise<Array<{ rawValue?: string }>>;
};

async function createQrReader(video: HTMLVideoElement): Promise<() => Promise<string | undefined>> {
  const Detector = (window as Window & {
    BarcodeDetector?: {
      new (options: { formats: string[] }): QrDetector;
      getSupportedFormats(): Promise<string[]>;
    };
  }).BarcodeDetector;
  let detector: QrDetector | undefined;
  try {
    if (Detector && (await Detector.getSupportedFormats()).includes('qr_code')) {
      detector = new Detector({ formats: ['qr_code'] });
    }
  } catch {
    // Use frame decoding if the browser cannot initialize its native detector.
  }

  const canvas = document.createElement('canvas');
  const context = canvas.getContext('2d', { willReadFrequently: true });
  return async () => {
    if (detector) {
      try {
        return (await detector.detect(video))[0]?.rawValue;
      } catch {
        detector = undefined;
      }
    }
    if (!context || !video.videoWidth || !video.videoHeight) return;
    const scale = Math.min(1, 960 / Math.max(video.videoWidth, video.videoHeight));
    const width = Math.max(1, Math.round(video.videoWidth * scale));
    const height = Math.max(1, Math.round(video.videoHeight * scale));
    if (canvas.width !== width) canvas.width = width;
    if (canvas.height !== height) canvas.height = height;
    context.drawImage(video, 0, 0, width, height);
    return jsQR(context.getImageData(0, 0, width, height).data, width, height)?.data;
  };
}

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
  const [cameraRequested, setCameraRequested] = useState(false);
  const [cameraOk, setCameraOk] = useState(false);
  const [cameraError, setCameraError] = useState<string | null>(null);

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
    if (!cameraRequested || !video) return;
    let cancelled = false;
    let stream: MediaStream | null = null;
    let timer: ReturnType<typeof setInterval> | null = null;

    const start = async () => {
      if (!window.isSecureContext) {
        setCameraError(window.location.protocol === 'http:'
          ? 'Bạn đang mở trang qua HTTP. Hãy dùng đường dẫn HTTPS của máy chủ để quét QR bằng camera.'
          : 'Trang này không có kết nối an toàn để mở camera. Hãy mở trực tiếp đường dẫn HTTPS của máy chủ.');
        setCameraRequested(false);
        return;
      }
      if (!navigator.mediaDevices?.getUserMedia) {
        setCameraError('Trình duyệt hiện tại không hỗ trợ truy cập camera từ trang web.');
        setCameraRequested(false);
        return;
      }
      try {
        stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: { ideal: 'environment' } },
        });
        if (cancelled) {
          stream.getTracks().forEach(track => track.stop());
          return;
        }
        video.srcObject = stream;
        await video.play();
        const readQr = await createQrReader(video);
        if (cancelled) return;
        setCameraOk(true);
        let reading = false;
        timer = setInterval(async () => {
          if (reading || cancelled || video.readyState < 2) return;
          reading = true;
          try {
            const raw = await readQr();
            if (!cancelled && raw?.trim()) {
              if (timer) clearInterval(timer);
              setCameraRequested(false);
              setCameraOk(false);
              void goToDevice(raw);
            }
          } catch {
            /* ignore frame errors */
          } finally {
            reading = false;
          }
        }, 800);
      } catch (error) {
        if (cancelled) return;
        stream?.getTracks().forEach(track => track.stop());
        video.srcObject = null;
        setCameraRequested(false);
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
  }, [cameraRequested, goToDevice]);

  return (
    <div>
      <PageHeader title="Quét QR thiết bị" subtitle="Mở thiết bị từ mã QR hoặc mã in trên tem" />
      <Card className="app-card" style={{ maxWidth: 560 }}>
        {cameraError && <Alert type="info" showIcon message={cameraError} style={{ marginBottom: 16 }} />}
        <Button
          style={{ marginBottom: 16 }}
          loading={cameraRequested && !cameraOk}
          onClick={() => {
            setCameraError(null);
            setCameraRequested(!cameraRequested);
            setCameraOk(false);
          }}
        >
          {cameraOk ? 'Tắt camera' : 'Mở camera'}
        </Button>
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
