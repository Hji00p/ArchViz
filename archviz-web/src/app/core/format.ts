/* Small text helpers the pages share: relative times, file sizes and names, brief previews. */

const MINUTE = 60;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;

/** "just now", "5 minutes ago", "yesterday", "3 days ago"; older dates as a short date. */
export function ago(value: string | null | undefined): string {
  if (!value) return '';
  const date = new Date(value);
  const seconds = (date.getTime() - Date.now()) / 1000;
  const abs = Math.abs(seconds);
  const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto' });

  if (abs < 45) return 'just now';
  if (abs < HOUR) return relative.format(Math.round(seconds / MINUTE), 'minute');
  if (abs < DAY) return relative.format(Math.round(seconds / HOUR), 'hour');
  if (abs < 7 * DAY) return relative.format(Math.round(seconds / DAY), 'day');

  const thisYear = date.getFullYear() === new Date().getFullYear();
  return date.toLocaleDateString('en', {
    day: 'numeric',
    month: 'short',
    year: thisYear ? undefined : 'numeric',
  });
}

/** 830 B, 12.4 KB, 3.1 MB. */
export function fileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}

/** The extension, at most four letters, or "file". */
export function fileExtension(name: string): string {
  const dot = name.lastIndexOf('.');
  return dot > 0 ? name.slice(dot + 1, dot + 5) : 'file';
}

export type FileKind = 'image' | 'drawing' | 'model' | 'other';

const KINDS: Record<Exclude<FileKind, 'other'>, string[]> = {
  image: ['jpg', 'jpeg', 'png', 'webp', 'gif', 'tif', 'tiff', 'heic'],
  drawing: ['pdf', 'dwg', 'dxf', 'svg'],
  model: ['max', 'skp', 'fbx', 'obj', 'blend', '3ds', 'rvt', 'ifc', 'c4d', 'glb', 'gltf'],
};

/** Pictures, drawings, 3D files or anything else; the file tags are coloured by it. */
export function fileKind(name: string): FileKind {
  const ext = fileExtension(name).toLowerCase();
  const kind = (Object.keys(KINDS) as (keyof typeof KINDS)[]).find((key) =>
    KINDS[key].includes(ext),
  );
  return kind ?? 'other';
}

/** The first non-empty line, for one-line previews of a brief. */
export function firstLine(text: string): string {
  return (
    text
      .split('\n')
      .find((line) => line.trim())
      ?.trim() ?? ''
  );
}
