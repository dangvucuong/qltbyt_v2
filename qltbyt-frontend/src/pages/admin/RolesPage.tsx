import { Alert, Button, Card, Checkbox, Form, Input, Popconfirm, Space, Tag, Typography, message } from 'antd';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, NavLink, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import axiosClient, { refreshSessionPermissions } from '@/api/axiosClient';
import { getPermissions, getRole, getRoles, rolesKey, type RoleItem } from '@/api/rolesApi';
import { PageHeader } from '@/components/PageHeader';
import './RolesPage.css';

type RoleForm = { code: string; name: string; description?: string; permissionCodes: string[] };
const reserved = new Set(['roles.read', 'roles.manage', 'users.assign_role']);
const actionNames: Record<string, string> = {
  assign_role: 'Gán vai trò', capture: 'Chụp ảnh', read: 'Xem', create: 'Tạo', update: 'Sửa', delete: 'Xóa', manage: 'Quản lý',
  import: 'Nhập danh sách', export: 'Xuất dữ liệu', attach: 'Tải tệp', preview: 'Xem trước',
  use: 'Ký số', read_financial: 'Xem dữ liệu tài chính', transfer: 'Điều chuyển', print: 'In',
  report_read: 'Xem báo cáo', report_export: 'Xuất báo cáo', import_stock: 'Lập phiếu nhập',
  export_stock: 'Lập phiếu xuất', import_catalog: 'Nhập danh mục', mark_read: 'Đánh dấu đã đọc',
};

function errorMessage(error: unknown) {
  const response = (error as { response?: { data?: { message?: string } } })?.response;
  return response?.data?.message || 'Không thực hiện được thao tác.';
}

const permissionNames: Record<string, string> = {
  'device_documents.update': 'Cập nhật liên kết hồ sơ',
  'device_files.manage': 'Quản lý tệp thiết bị',
  'device_events.read': 'Xem sự cố',
  'device_events.create': 'Báo sự cố',
  'device_events.update': 'Xử lý sự cố',
  'event_keywords.read': 'Xem từ khóa',
  'event_keywords.create': 'Thêm từ khóa',
  'legacy_usage.create': 'Ghi nhật ký cũ',
  'legacy_usage.capture': 'Chụp ảnh nhật ký cũ',
  'users.read': 'Xem tài khoản',
  'users.create': 'Tạo tài khoản',
  'users.update': 'Sửa tài khoản',
  'users.delete': 'Xóa tài khoản',
  'roles.read': 'Xem vai trò',
  'roles.manage': 'Quản lý vai trò',
  'audit_logs.read': 'Xem nhật ký hệ thống',
  'notifications.read': 'Xem thông báo',
};

export function RolesPage() {
  return <RoleEditorPage />;
}

function RoleSidebar({ selectedId }: { selectedId?: number }) {
  const [search, setSearch] = useState('');
  const roles = useQuery({ queryKey: rolesKey, queryFn: getRoles });
  const term = search.trim().toLocaleLowerCase('vi');
  const filtered = (roles.data ?? []).filter(role =>
    [role.name, role.description].some(value => value?.toLocaleLowerCase('vi').includes(term)));
  return <Card size="small" className="role-sidebar" title="Vai trò"
    extra={<Link to="/admin/roles/new"><Button type="primary" size="small">Tạo vai trò</Button></Link>}>
    <Input allowClear aria-label="Tìm vai trò" placeholder="Tìm vai trò" value={search}
      onChange={event => setSearch(event.target.value)} />
    {roles.isError && <Alert type="error" message="Không tải được danh sách vai trò." />}
    {roles.isSuccess && !filtered.length && <Typography.Text type="secondary">Không tìm thấy vai trò.</Typography.Text>}
    <nav className="role-sidebar-list" aria-label="Danh sách vai trò">
      {filtered.map(role => <NavLink key={role.id} to={`/admin/roles/${role.id}`} end
        className={role.id === selectedId ? 'role-selected' : undefined}>
        <strong>{role.name}</strong>
        <span>{role.accountCount} tài khoản{role.isActive ? '' : ' · Đã tắt'}</span>
        {role.description && <span>{role.description}</span>}
      </NavLink>)}
    </nav>
  </Card>;
}

export function RoleEditorPage() {
  const { id } = useParams();
  const [params] = useSearchParams();
  const location = useLocation();
  const creating = !id && location.pathname.endsWith('/new');
  const roles = useQuery({ queryKey: rolesKey, queryFn: getRoles });
  const selectedId = id ? Number(id) : creating ? undefined : roles.data?.[0]?.id;
  const selectedRole = roles.data?.find(item => item.id === selectedId);
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const role = useQuery({
    queryKey: [...rolesKey, selectedId],
    queryFn: () => getRole(selectedId!),
    enabled: selectedId !== undefined,
  });
  const permissions = useQuery({ queryKey: ['permission-catalog'], queryFn: getPermissions });
  const editing = role.data;
  const systemAdmin = editing?.code === 'SYSTEM_ADMIN' && editing.isSystem;
  const viewPath = selectedId ? `/admin/roles/${selectedId}` : '/admin/roles';
  const canEdit = creating || (!systemAdmin && params.get('mode') === 'edit');
  const groups = new Map<string, NonNullable<typeof permissions.data>>();
  for (const permission of permissions.data ?? []) {
    if (!groups.has(permission.group)) groups.set(permission.group, []);
    groups.get(permission.group)!.push(permission);
  }
  const changed = () => {
    void queryClient.invalidateQueries({ queryKey: rolesKey });
    void queryClient.invalidateQueries({ queryKey: ['users'] });
    void refreshSessionPermissions().catch(() => undefined);
  };
  const changeStatus = useMutation({
    mutationFn: ({ role, remove }: { role: RoleItem; remove?: boolean }) =>
      axiosClient.post(`/api/roles/${role.id}/${remove ? 'delete' : 'status'}`,
        remove ? undefined : { isActive: !role.isActive }),
    onSuccess: (_, { remove }) => { changed(); if (remove) navigate('/admin/roles'); message.success('Đã cập nhật vai trò.'); },
    onError: (error) => message.error(errorMessage(error)),
  });
  const save = useMutation({
    mutationFn: (values: RoleForm) => axiosClient.post(
      id ? `/api/roles/${id}/update` : '/api/roles', values),
    onSuccess: ({ data }) => {
      changed();
      message.success('Đã lưu vai trò.');
      navigate(data?.data?.id ? `/admin/roles/${data.data.id}` : viewPath);
    },
    onError: (error) => message.error(errorMessage(error)),
  });

  return <>
    <PageHeader title="Vai trò và quyền" />
    <div className="role-workspace">
      <RoleSidebar selectedId={selectedId} />
      <Card loading={roles.isLoading || Boolean(selectedId && role.isLoading) || permissions.isLoading}>
        {!creating && !editing ? (
          role.isError ? <Alert type="error" message="Không tải được vai trò." /> : <Typography.Text>Chọn hoặc tạo một vai trò.</Typography.Text>
        ) : <>
        <h2 className="role-detail-title">{creating ? 'Tạo vai trò' : editing?.name}</h2>
        {editing && <Space wrap className="role-detail-toolbar">
          <Tag color={editing.isActive ? 'green' : undefined}>{editing.isActive ? 'Đang dùng' : 'Đã tắt'}</Tag>
          <span>{editing.permissionCodes.length} quyền</span>
          <Link to={viewPath}><Button type={!canEdit ? 'primary' : 'default'}>Xem</Button></Link>
          {!systemAdmin && <Link to={viewPath + '?mode=edit'}><Button type={canEdit ? 'primary' : 'default'}>Chỉnh sửa</Button></Link>}
          {!systemAdmin && selectedRole && <Popconfirm title={editing.isActive ? 'Vô hiệu hóa vai trò?' : 'Bật lại vai trò?'}
            onConfirm={() => changeStatus.mutate({ role: selectedRole })}>
            <Button disabled={changeStatus.isPending || (editing.isActive && selectedRole.accountCount > 0)}>
              {editing.isActive ? 'Vô hiệu hóa' : 'Bật lại'}
            </Button>
          </Popconfirm>}
          {!editing.isSystem && selectedRole && <Popconfirm title="Xóa vai trò này?"
            onConfirm={() => changeStatus.mutate({ role: selectedRole, remove: true })}>
            <Button danger disabled={changeStatus.isPending || selectedRole.accountCount > 0}>Xóa</Button>
          </Popconfirm>}
        </Space>}
        {!canEdit && editing?.description && <Typography.Paragraph>{editing.description}</Typography.Paragraph>}
        <Form key={`${selectedId ?? 'new'}-${canEdit}`} layout="vertical" initialValues={editing ?? { permissionCodes: [] }}
          onFinish={(values: RoleForm) => { if (canEdit) save.mutate({ ...values, permissionCodes: values.permissionCodes ?? [] }); }}
          disabled={!canEdit}>
        {canEdit && <>
        <Form.Item name="code" label="Mã vai trò" rules={[{ required: true, pattern: /^[a-zA-Z0-9_]{1,100}$/ }]}>
          <Input disabled={Boolean(editing)} placeholder="Ví dụ: XEM_THIET_BI" />
        </Form.Item>
        <Form.Item name="name" label="Tên vai trò" rules={[{ required: true, whitespace: true }]}><Input maxLength={200} /></Form.Item>
        <Form.Item name="description" label="Mô tả"><Input.TextArea maxLength={500} /></Form.Item>
        </>}
        {systemAdmin ? <Alert type="info" message="Vai trò quản trị hệ thống luôn có tất cả quyền." /> :
          <Typography.Paragraph type="secondary">Cấp quyền xem tương ứng nếu người dùng cần mở trang để sửa, xuất hoặc duyệt dữ liệu.</Typography.Paragraph>}
        {permissions.isError && <Alert type="error" message="Không tải được danh mục quyền." />}
        <Form.Item shouldUpdate={(previous, current) => previous.permissionCodes !== current.permissionCodes}>
          {({ getFieldValue, setFieldValue }) => {
            const selected = new Set<string>(getFieldValue('permissionCodes') ?? []);
            return <Form.Item name="permissionCodes" label="Quyền chức năng">
              <Checkbox.Group className="role-permission-groups">
                {[...groups].map(([group, items]) => {
                  const editableCodes = items.map(item => item.code).filter(code => !reserved.has(code));
                  const count = editableCodes.filter(code => selected.has(code)).length;
                  const label = group === 'Thông báo và audit' ? 'Thông báo và nhật ký' : group;
                  return <section key={group} className="role-permission-section" aria-label={label}>
                    <div className="role-permission-heading">
                      <h3 className="role-permission-title">{label}</h3>
                      {canEdit && editableCodes.length > 0 && <Checkbox
                        skipGroup
                        aria-label={`Chọn tất cả quyền trong nhóm ${label}`}
                        checked={count === editableCodes.length}
                        indeterminate={count > 0 && count < editableCodes.length}
                        onChange={({ target }) => {
                          const next = new Set<string>(getFieldValue('permissionCodes') ?? []);
                          for (const code of editableCodes) {
                            if (target.checked) next.add(code);
                            else next.delete(code);
                          }
                          setFieldValue('permissionCodes', [...next]);
                        }}
                      >Chọn tất cả</Checkbox>}
                    </div>
                    <div className="role-permission-options">{items.map((item) => <Checkbox key={item.code} value={item.code} disabled={reserved.has(item.code)}>
                      {permissionNames[item.code] ?? actionNames[item.code.split('.')[1]] ?? 'Quyền chức năng'}
                    </Checkbox>)}</div>
                  </section>;
                })}
              </Checkbox.Group>
            </Form.Item>;
          }}
        </Form.Item>
        {canEdit && <Space>
          <Button type="primary" htmlType="submit" loading={save.isPending} disabled={!permissions.isSuccess}>Lưu</Button>
          <Link to={viewPath}>Hủy</Link>
        </Space>}
      </Form>
      </>}
      </Card>
    </div>
  </>;
}
