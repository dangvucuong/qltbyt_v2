import { brand } from '@/theme/appTheme';
import { statusTone } from '@/theme/statusTone';

/**
 * Màu biểu đồ: hai mục cạnh nhau cách nhau ~137° trên vòng màu,
 * nên không bị hai cột liền kề cùng một họ xanh / đỏ.
 */

function hslToHex(hue: number, saturation: number, lightness: number): string {
  const sat = saturation / 100;
  const lig = lightness / 100;
  const chroma = (1 - Math.abs(2 * lig - 1)) * sat;
  const sector = hue / 60;
  const x = chroma * (1 - Math.abs((sector % 2) - 1));
  let red = 0;
  let green = 0;
  let blue = 0;
  if (sector < 1) {
    red = chroma;
    green = x;
  } else if (sector < 2) {
    red = x;
    green = chroma;
  } else if (sector < 3) {
    green = chroma;
    blue = x;
  } else if (sector < 4) {
    green = x;
    blue = chroma;
  } else if (sector < 5) {
    red = x;
    blue = chroma;
  } else {
    red = chroma;
    blue = x;
  }
  const match = lig - chroma / 2;
  const channel = (value: number) =>
    Math.round((value + match) * 255)
      .toString(16)
      .padStart(2, '0');
  return `#${channel(red)}${channel(green)}${channel(blue)}`;
}

/** Bộ màu đã chọn sẵn: các sắc kề nhau thuộc họ khác nhau (đỏ, xanh dương, xanh lá, cam, tím...). */
const PALETTE = [
  '#DC2626',
  '#2563EB',
  '#16A34A',
  '#D97706',
  '#7C3AED',
  '#0891B2',
  '#DB2777',
  '#854D0E',
  '#4F46E5',
  '#0F766E',
  '#C2410C',
  '#0369A1',
  '#A21CAF',
  '#3F6212',
  '#BE123C',
  '#1E3A8A',
  '#A16207',
  '#0E7490',
  '#6D28D9',
  '#B45309',
];

/** Màu thứ index. Hết bảng màu thì tiếp tục theo góc vàng, lệch độ sáng để không trùng sắc đã dùng. */
export function colorAt(index: number): string {
  if (index < PALETTE.length) return PALETTE[index];
  const extra = index - PALETTE.length;
  const hue = (extra * 137.508 + 20) % 360;
  const lightness = 36 + (extra % 3) * 10;
  const saturation = extra % 2 === 0 ? 72 : 58;
  return hslToHex(hue, saturation, lightness);
}

/** Hai đại lượng khác tính chất: số lượng và giá trị. */
export const MEASURE_COLORS = {
  count: brand.primary,
  value: '#7652A0',
} as const;

/** Trạng thái dùng cùng quy ước với nhãn trên hồ sơ; nhóm loại dùng các sắc riêng. */
export function colorsForLabels(labels: string[], byNature = false): string[] {
  return labels.map((label, index) => {
    if (!byNature) return colorAt(index);
    const tone = statusTone(label);
    return tone === 'danger' ? brand.error : brand[tone];
  });
}
