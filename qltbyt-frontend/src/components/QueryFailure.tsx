import { Alert, Button } from 'antd';
import { userMessage } from '@/utils/userMessage';

export function QueryFailure({ error, fallback, onRetry, loading }: {
  error: unknown;
  fallback: string;
  onRetry: () => void;
  loading?: boolean;
}) {
  return <Alert className="workflow-notice" type="error" showIcon
    message={userMessage(error, fallback)}
    action={<Button size="small" loading={loading} onClick={onRetry}>Thử lại</Button>} />;
}
