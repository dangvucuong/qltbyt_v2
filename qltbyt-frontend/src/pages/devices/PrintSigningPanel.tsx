import { Alert, Button, Space, Spin } from 'antd';
import { useEffect, useRef, useState } from 'react';
import type { PointerEvent } from 'react';
import { getDocument, GlobalWorkerOptions } from 'pdfjs-dist';
import type { PDFDocumentProxy, PageViewport } from 'pdfjs-dist';
import workerUrl from 'pdfjs-dist/build/pdf.worker.min.mjs?worker&url';
import axiosClient from '@/api/axiosClient';
import { userMessage } from '@/utils/userMessage';
import { apiUrl } from '@/utils/apiBase';
import { ProtectedFileLink } from '@/components/ProtectedFileLink';
import { useAuthStore } from '@/store/authStore';
import type { DeviceFile } from '@/types/api';
import axios from 'axios';
import { useQueryClient } from '@tanstack/react-query';

GlobalWorkerOptions.workerSrc = workerUrl;

type Point = { x: number; y: number };
type Selection = { start: Point; end: Point };
type Status = { state: string; transactionId: string; file?: DeviceFile };

function signingError(error: unknown, fallback: string) {
  if (axios.isAxiosError<{ message?: string }>(error) &&
      error.response?.status === 502 && typeof error.response.data?.message === 'string')
    return error.response.data.message;
  return userMessage(error, fallback);
}

const states: Record<string, string> = {
  pending: 'Đang chờ duyệt. Hãy mở ứng dụng CA2 RS và xác nhận bằng PIN.',
  signed: 'Đã nhận chữ ký. Đang gắn dấu thời gian và lưu phiếu.',
  completed: 'Đã ký số và lưu phiếu vào hồ sơ thiết bị.',
  rejected: 'Yêu cầu ký đã bị từ chối. Hãy mở lại phiếu để ký lại.',
  expired: 'Yêu cầu ký đã hết hạn. Hãy mở lại phiếu để ký lại.',
  failed: 'CA2 RS không hoàn tất yêu cầu ký. Hãy mở lại phiếu để thử lại.',
};

export function PrintSigningPanel({ deviceId, sessionId, pdfUrl }: {
  deviceId: number; sessionId: string; pdfUrl: string;
}) {
  const queryClient = useQueryClient();
  const token = useAuthStore((state) => state.token);
  const protectedMode = useAuthStore((state) => state.user?.permissionModeEnabled);
  const canvas = useRef<HTMLCanvasElement>(null);
  const viewport = useRef<PageViewport>();
  const [loaded, setLoaded] = useState<{ url: string; pdf: PDFDocumentProxy }>();
  const [page, setPage] = useState(1);
  const [ready, setReady] = useState(false);
  const [choosing, setChoosing] = useState(false);
  const [selection, setSelection] = useState<Selection>();
  const dragging = useRef<Point>();
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState<Status>();
  const [error, setError] = useState('');
  const [pollAttempt, setPollAttempt] = useState(0);
  const endpoint = `/api/devices/${deviceId}/print-signing/${sessionId}`;
  const waiting = status?.state === 'pending' || status?.state === 'signed';
  const filePath = status?.file?.path;
  const signedUrl = filePath?.startsWith('FILELUU/') ? apiUrl(`/files/${filePath.slice(8)}`) : undefined;
  const activeUrl = signedUrl ?? pdfUrl;
  const document = loaded?.url === activeUrl ? loaded.pdf : undefined;

  useEffect(() => {
    const task = getDocument({ url: activeUrl, isEvalSupported: false,
      httpHeaders: signedUrl && protectedMode && token ? { Authorization: `Bearer ${token}` } : undefined });
    let cancelled = false;
    setReady(false);
    void task.promise.then((pdf) => {
      if (!cancelled) setLoaded({ url: activeUrl, pdf });
    }).catch(() => {
      if (!cancelled) setError(signedUrl
        ? 'Phiếu đã được lưu nhưng chưa hiển thị được tại đây. Hãy dùng nút Mở phiếu đã ký.'
        : 'Không hiển thị được nội dung phiếu PDF.');
    });
    return () => { cancelled = true; void task.destroy().catch(() => undefined); };
  }, [activeUrl, signedUrl, protectedMode, token]);

  useEffect(() => {
    if (!document || !canvas.current) return;
    const element = canvas.current;
    let cancelled = false;
    let cancelRender: (() => void) | undefined;
    setReady(false);
    void (async () => {
      const pdfPage = await document.getPage(page);
      if (cancelled) return;
      const view = pdfPage.getViewport({ scale: 1.5 });
      const context = element.getContext('2d');
      if (!context) throw new Error('Canvas unavailable');
      viewport.current = view;
      element.width = Math.ceil(view.width);
      element.height = Math.ceil(view.height);
      const render = pdfPage.render({ canvasContext: context, viewport: view });
      cancelRender = () => render.cancel();
      await render.promise;
      if (!cancelled) setReady(true);
    })().catch(() => { if (!cancelled) setError('Không hiển thị được trang PDF.'); });
    return () => { cancelled = true; cancelRender?.(); };
  }, [document, page]);

  useEffect(() => {
    if (status?.state !== 'pending' && status?.state !== 'signed') return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout>;
    const poll = async () => {
      try {
        const response = await axiosClient.post<Status>(`${endpoint}/status`, undefined, { signal: controller.signal });
        if (controller.signal.aborted) return;
        if (response.data.state === 'completed') {
          setSelection(undefined);
          void queryClient.invalidateQueries({ queryKey: ['device', deviceId] });
        }
        setStatus(response.data);
        setError('');
        if (response.data.state === 'pending' || response.data.state === 'signed')
          timer = setTimeout(poll, 3000);
      } catch (err) {
        if (!controller.signal.aborted) setError(signingError(err, 'Chưa lấy được kết quả ký.'));
      }
    };
    timer = setTimeout(poll, 1500);
    return () => { controller.abort(); clearTimeout(timer); };
  }, [endpoint, status?.state, pollAttempt, queryClient, deviceId]);

  function getPoint(event: PointerEvent<HTMLDivElement>): Point {
    const box = event.currentTarget.getBoundingClientRect();
    return {
      x: Math.max(0, Math.min(1, (event.clientX - box.left) / box.width)),
      y: Math.max(0, Math.min(1, (event.clientY - box.top) / box.height)),
    };
  }

  async function sign() {
    const view = viewport.current;
    if (!selection || !view || busy || status) return;
    const { start, end } = selection;
    const [x1, y1] = view.convertToPdfPoint(start.x * view.width, start.y * view.height);
    const [x2, y2] = view.convertToPdfPoint(end.x * view.width, end.y * view.height);
    const width = Math.abs(x2 - x1);
    const height = Math.abs(y2 - y1);
    if (width < 20 || height < 12) {
      setError('Vùng ký quá nhỏ. Hãy khoanh lại.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      const response = await axiosClient.post<Status>(`${endpoint}/sign`, {
        page, x: Math.min(x1, x2), y: Math.min(y1, y2), width, height,
      });
      setStatus(response.data);
      setChoosing(false);
    } catch (err) {
      setError(signingError(err, 'Chưa gửi được yêu cầu ký. Hãy thử lại trên phiên này.'));
    } finally {
      setBusy(false);
    }
  }

  function changePage(next: number) {
    setSelection(undefined);
    dragging.current = undefined;
    setPage(next);
  }

  return (
    <div style={{ width: '100%', padding: 12 }}>
      <Space wrap style={{ marginBottom: 12 }}>
        <Button disabled={page <= 1 || busy} onClick={() => changePage(page - 1)}>Trang trước</Button>
        <span>{page} / {document?.numPages ?? '…'}</span>
        <Button disabled={!document || page >= document.numPages || busy}
          onClick={() => changePage(page + 1)}>Trang sau</Button>
        {!status && <Button disabled={!ready || busy} onClick={() => {
          setError('');
          setSelection(undefined);
          setChoosing(true);
        }}>{choosing ? 'Khoanh lại' : 'Ký số'}</Button>}
        {choosing && <Button type="primary" loading={busy} disabled={!selection || !ready}
          onClick={() => void sign()}>Xác nhận ký</Button>}
        {signedUrl && <ProtectedFileLink href={signedUrl}>Tải phiếu đã ký</ProtectedFileLink>}
        {error && (status?.state === 'pending' || status?.state === 'signed') &&
          <Button onClick={() => {
            setError('');
            setPollAttempt((previous) => previous + 1);
          }}>Kiểm tra lại trạng thái</Button>}
      </Space>
      {choosing && <Alert message="Kéo trên trang PDF để khoanh vùng chữ ký." type="info" showIcon />}
      {status && <Alert message={states[status.state] ?? status.state} description={`Giao dịch ${status.transactionId}`}
        type={status.state === 'completed' ? 'success' : 'info'} showIcon
        icon={waiting && !error ? <Spin size="small" /> : undefined} />}
      {error && <Alert message={error} type="error" showIcon />}
      {signedUrl && (!document || !ready) && !error && <Spin style={{ display: 'block', margin: 16 }} />}
      <div style={{ position: 'relative', maxWidth: 920, margin: '12px auto', lineHeight: 0,
        display: document && ready ? 'block' : 'none' }}>
        <canvas ref={canvas} style={{ width: '100%', height: 'auto' }}
          aria-label={signedUrl ? 'Trang phiếu PDF đã ký' : 'Trang phiếu PDF'} />
        <div style={{ position: 'absolute', inset: 0, touchAction: choosing ? 'none' : 'auto', cursor: choosing ? 'crosshair' : 'default' }}
          onPointerDown={(event) => {
            if (!choosing || busy || event.button !== 0) return;
            const start = getPoint(event);
            dragging.current = start;
            event.currentTarget.setPointerCapture(event.pointerId);
            setSelection({ start, end: start });
          }}
          onPointerMove={(event) => {
            if (dragging.current) setSelection({ start: dragging.current, end: getPoint(event) });
          }}
          onPointerUp={(event) => {
            if (dragging.current) setSelection({ start: dragging.current, end: getPoint(event) });
            dragging.current = undefined;
          }}
          onPointerCancel={() => { dragging.current = undefined; setSelection(undefined); }}
        >
          {selection && <div style={{
            position: 'absolute', pointerEvents: 'none', border: '2px solid #1677ff',
            background: 'rgba(22,119,255,.18)',
            left: `${Math.min(selection.start.x, selection.end.x) * 100}%`,
            top: `${Math.min(selection.start.y, selection.end.y) * 100}%`,
            width: `${Math.abs(selection.start.x - selection.end.x) * 100}%`,
            height: `${Math.abs(selection.start.y - selection.end.y) * 100}%`,
          }} />}
        </div>
      </div>
    </div>
  );
}
