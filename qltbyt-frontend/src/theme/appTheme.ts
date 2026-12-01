import type { ThemeConfig } from 'antd';

/** Tone màu theo brand DVC Techflow (dvctechflow.com / logo). */
export const brand = {
  primary: '#176B9C',
  primaryBright: '#2698D4',
  primaryDeep: '#216CB5',
  navy: '#003366',
  navyDark: '#0a1628',
  sidebarFrom: '#0a1f3d',
  sidebarTo: '#0c2d5c',
  info: '#176B9C',
  success: '#197044',
  warning: '#9A5500',
  error: '#A62435',
  neutral: '#516173',
  ink: '#183349',
  muted: '#506578',
  surface: '#F4F7FA',
  border: '#D6E2EC',
} as const;

export const appTheme: ThemeConfig = {
  token: {
    colorPrimary: brand.primary,
    colorInfo: brand.info,
    colorSuccess: brand.success,
    colorWarning: brand.warning,
    colorError: brand.error,
    colorLink: brand.primary,
    colorText: brand.ink,
    colorTextSecondary: brand.muted,
    colorTextHeading: brand.ink,
    colorBorder: '#A8BAC9',
    colorBorderSecondary: brand.border,
    colorPrimaryHover: '#105980',
    colorPrimaryActive: '#0E4D72',
    borderRadius: 8,
    fontFamily: "'Be Vietnam Pro', system-ui, -apple-system, sans-serif",
    fontSize: 14,
    lineHeight: 1.55,
    controlHeight: 36,
    colorBgLayout: brand.surface,
  },
  components: {
    Layout: {
      headerBg: '#ffffff',
      bodyBg: brand.surface,
      siderBg: brand.sidebarFrom,
    },
    Menu: {
      darkItemBg: 'transparent',
      darkItemSelectedBg: brand.primary,
      darkItemSelectedColor: '#fff',
      darkItemHoverBg: 'rgba(38, 152, 212, 0.18)',
    },
    Table: {
      headerBg: '#EDF3F8',
      headerColor: brand.ink,
      borderColor: brand.border,
      rowHoverBg: '#F1F7FC',
    },
    Button: {
      primaryShadow: '0 1px 2px rgba(23, 107, 156, 0.18)',
    },
  },
};
