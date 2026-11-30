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
  count: '#1D4ED8',
  value: '#EA580C',
} as const;

/**
 * Trạng thái theo tính chất. Mỗi tên một màu, các tính chất khác nhau không cùng sắc.
 * Quy tắc dài hơn được xét trước để "không hoạt động" không ăn mất "hoạt động".
 */
const STATUS_RULES: { test: RegExp; color: string }[] = [
  { test: /không hoạt|báo hỏng|\bhỏng\b/i, color: '#DC2626' },
  { test: /cần sửa/i, color: '#D97706' },
  { test: /chưa sử dụng|chưa đưa/i, color: '#64748B' },
  { test: /đang hoạt/i, color: '#15803D' },
  { test: /đang sử dụng/i, color: '#1D4ED8' },
  { test: /đề nghị kiểm tra/i, color: '#0891B2' },
  { test: /yêu cầu khác/i, color: '#7C3AED' },
  { test: /sửa chữa/i, color: '#C2410C' },
  { test: /kiểm định/i, color: '#0E7490' },
  { test: /hiệu chuẩn/i, color: '#4F46E5' },
  { test: /bảo trì/i, color: '#A16207' },
  { test: /bảo hành/i, color: '#DB2777' },
  { test: /^mới$/i, color: '#65A30D' },
  { test: /đang xử lý/i, color: '#C026D3' },
  { test: /đã xử lý/i, color: '#0F766E' },
  { test: /đang thực hiện/i, color: '#0369A1' },
  { test: /đã thực hiện/i, color: '#854D0E' },
];

function nextFreeColor(used: Set<string>, cursor: { value: number }): string {
  let color = colorAt(cursor.value);
  while (used.has(color)) {
    cursor.value += 1;
    color = colorAt(cursor.value);
  }
  cursor.value += 1;
  return color;
}

/** Mỗi nhãn một màu. Trạng thái đã biết giữ màu theo tính chất; còn lại lấy sắc kế tiếp chưa dùng. */
export function colorsForLabels(labels: string[], byNature = false): string[] {
  const used = new Set<string>();
  const cursor = { value: 0 };
  return labels.map((label) => {
    const text = label.trim();
    const preset = byNature ? STATUS_RULES.find((rule) => rule.test.test(text))?.color : undefined;
    const color = preset && !used.has(preset) ? preset : nextFreeColor(used, cursor);
    used.add(color);
    return color;
  });
}
