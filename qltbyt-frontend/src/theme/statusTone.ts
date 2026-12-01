export type StatusTone = 'success' | 'warning' | 'danger' | 'neutral' | 'info';

export function statusTone(label?: string): StatusTone {
  const text = (label ?? '').toLowerCase().normalize('NFD')
    .replace(/\p{M}/gu, '').replace(/đ/g, 'd').trim();
  if (/qua han|het han|hong|thu hoi/.test(text) && !/chua het han|sap het han/.test(text)) return 'danger';
  if (/khong hoat dong|ngung|dung su dung|thanh ly|chua su dung|chua dua/.test(text)) return 'neutral';
  if (/cho |sap |can sua|dang xu ly|dang sua|sua chua/.test(text)) return 'warning';
  if (/da xu ly|da chuyen giao|da hoan tat|hoat dong|dang su dung|con hieu luc/.test(text)) return 'success';
  if (/dang |kiem tra|kiem dinh/.test(text)) return 'info';
  return 'neutral';
}
