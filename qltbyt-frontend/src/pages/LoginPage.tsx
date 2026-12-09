import { Alert, Button, Card, Form, Input, message, Typography } from 'antd';
import { Link, Navigate, useNavigate } from 'react-router-dom';
import { useEffect, useState } from 'react';
import axios from 'axios';
import axiosClient from '@/api/axiosClient';
import type { ApiResponse, LoginResponse } from '@/types/api';
import { useAuthStore } from '@/store/authStore';
import { userMessage } from '@/utils/userMessage';

function licenseMessage(status: unknown) {
  switch (status) {
    case 'pending': return 'Giấy phép đang chờ cấp. Vui lòng liên hệ quản trị viên.';
    case 'expired': return 'Giấy phép đã hết hạn. Vui lòng liên hệ quản trị viên để gia hạn.';
    case 'revoked': return 'Giấy phép đã bị thu hồi. Vui lòng liên hệ quản trị viên.';
    case 'unverified': return 'Chưa xác minh được giấy phép. Vui lòng thử lại hoặc liên hệ quản trị viên.';
    default: return '';
  }
}

export function LoginPage() {
  const navigate = useNavigate();
  const setAuth = useAuthStore((s) => s.setAuth);
  const token = useAuthStore((s) => s.token);

  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [licenseError, setLicenseError] = useState('');
  const [statusAttempt, setStatusAttempt] = useState(0);

  useEffect(() => {
    if (token) return;
    const controller = new AbortController();
    axiosClient.get<{ status?: unknown }>('/api/license/status', {
      signal: controller.signal,
      timeout: 10000,
    }).then(({ data }) => {
      if (controller.signal.aborted) return;
      const blocked = licenseMessage(data?.status);
      if (blocked || (statusAttempt > 0 && data?.status === 'active')) {
        setLicenseError(blocked);
      }
    }).catch(() => {
      // The status route is only available in Production. Login remains authoritative.
      if (!controller.signal.aborted && statusAttempt > 0) {
        message.error('Không kiểm tra lại được giấy phép. Vui lòng thử lại.');
      }
    });
    return () => controller.abort();
  }, [token, statusAttempt]);

  if (token) return <Navigate to="/dashboard" replace />;

  const onFinish = async (values: { username: string; password: string }) => {
    if (submitting || licenseError) return;
    setSubmitting(true);
    setError('');
    try {
      const res = await axiosClient.post<ApiResponse<LoginResponse>>('/api/auth/login', {
        username: values.username.trim(),
        password: values.password,
      });
      const body = res.data;
      if (!body.success || !body.data) {
        setError(userMessage(new Error(body.message), 'Không đăng nhập được. Vui lòng thử lại.'));
        return;
      }
      setAuth(body.data.token, body.data.user);
      message.success('Đăng nhập thành công');
      navigate('/dashboard');
    } catch (err: unknown) {
      const status = axios.isAxiosError(err) ? err.response?.status : undefined;
      const blocked = axios.isAxiosError(err) && status === 503
        ? licenseMessage(err.response?.data?.status)
        : '';
      if (blocked) setLicenseError(blocked);
      else if (status === 401) setError('Sai tên đăng nhập hoặc mật khẩu.');
      else if (status === 404) setError('Không tìm thấy dịch vụ đăng nhập. Hãy liên hệ quản trị viên.');
      else setError(userMessage(err, 'Không đăng nhập được. Vui lòng kiểm tra thông tin và thử lại.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="app-login-root">
      <div className="app-login-hero">
        <div className="app-login-hero-brand">
          <img
            className="app-login-hero-logo"
            src="/brand/dvc-techflow-logo.png"
            alt="DVC Techflow"
          />
          <div>
            <div className="app-login-hero-brand-name">DVC TECHFLOW</div>
            <div className="app-login-hero-brand-tag">Làm chủ công nghệ – Làm chủ tương lai</div>
          </div>
        </div>
        <h1>Hệ thống quản lý thiết bị y tế</h1>
        <p>
          Theo dõi tài sản, kiểm định và vận hành thiết bị trên một nền tảng thống nhất,
          phù hợp quy trình bệnh viện.
        </p>
        <div className="app-login-hero-tags">
          <span className="app-login-hero-tag">An toàn</span>
          <span className="app-login-hero-tag">Chính xác</span>
          <span className="app-login-hero-tag">Hiệu quả</span>
        </div>
      </div>
      <div className="app-login-panel">
        <Card className="app-login-card" bordered={false}>
          <Typography.Title level={4} style={{ marginBottom: 4, fontWeight: 700 }}>
            Đăng nhập
          </Typography.Title>
          <Typography.Paragraph type="secondary" style={{ marginBottom: 24 }}>
            Sử dụng tài khoản được cấp để truy cập hệ thống.
          </Typography.Paragraph>
          {error && <Alert className="workflow-notice" type="error" showIcon message={error} />}
          {licenseError && (
            <Alert
              className="workflow-notice"
              type="warning"
              showIcon
              message={licenseError}
              action={
                <Button size="small" onClick={() => setStatusAttempt((attempt) => attempt + 1)}>
                  Kiểm tra lại
                </Button>
              }
            />
          )}
          <Form layout="vertical" onFinish={onFinish} size="large">
            <Form.Item
              name="username"
              label="Tài khoản"
              rules={[{ required: true, message: 'Nhập tài khoản' }]}
            >
              <Input placeholder="admin" autoComplete="username" />
            </Form.Item>
            <Form.Item
              name="password"
              label="Mật khẩu"
              rules={[{ required: true, message: 'Nhập mật khẩu' }]}
            >
              <Input.Password placeholder="Mật khẩu" autoComplete="current-password" />
            </Form.Item>
            <Button type="primary" htmlType="submit" block loading={submitting} disabled={!!licenseError} style={{ height: 44 }}>
              Đăng nhập
            </Button>
            <div style={{ textAlign: 'center', marginTop: 12 }}>
              <Link to="/forgot-password">Quên mật khẩu?</Link>
            </div>
          </Form>
          <Typography.Paragraph type="secondary" style={{ marginTop: 20, fontSize: 12 }}>
            Tài khoản demo: admin / kythuat / user — mật khẩu Sample@123
          </Typography.Paragraph>
        </Card>
        <footer className="app-login-footer">
          <div className="app-login-footer-copy">
            © {new Date().getFullYear()} DVC TECHFLOW. Bảo lưu mọi quyền.
          </div>
          <div className="app-login-footer-meta">
            Công ty cổ phần giải pháp công nghệ và chuyển đổi số DVC
          </div>
          <div className="app-login-footer-links">
            <a href="https://dvctechflow.com" target="_blank" rel="noreferrer">
              dvctechflow.com
            </a>
            <span>·</span>
            <a href="tel:0962839367">Hotline 0962 8393 67</a>
            <span>·</span>
            <a href="mailto:info@dvctechflow.com">info@dvctechflow.com</a>
          </div>
        </footer>
      </div>
    </div>
  );
}
