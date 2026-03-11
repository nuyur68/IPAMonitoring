export type ExcelCell = string | number | boolean | null | undefined;

interface ExportTableToExcelParams {
  fileName: string;
  sheetName: string;
  headers: string[];
  rows: ExcelCell[][];
}

function escapeHtml(value: string): string {
  return value
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function cellValue(value: ExcelCell): string {
  if (value === null || value === undefined) {
    return "";
  }

  if (typeof value === "boolean") {
    return value ? "Да" : "Нет";
  }

  return String(value);
}

function sanitizeFileName(value: string): string {
  return value
    .replace(/[\\/:*?"<>|]+/g, "-")
    .replace(/\s+/g, " ")
    .trim();
}

export function buildDatedExcelFileName(baseName: string): string {
  const safeBase = sanitizeFileName(baseName) || "export";
  const stamp = new Date().toISOString().slice(0, 16).replace("T", "_").replace(":", "-");
  return `${safeBase}_${stamp}.xls`;
}

export function exportTableToExcel(params: ExportTableToExcelParams): void {
  const headerHtml = params.headers.map((header) => `<th>${escapeHtml(header)}</th>`).join("");
  const rowsHtml = params.rows
    .map((row) => `<tr>${row.map((value) => `<td>${escapeHtml(cellValue(value))}</td>`).join("")}</tr>`)
    .join("");

  const generatedAt = new Date().toLocaleString("ru-RU");
  const html = `<!DOCTYPE html>
<html xmlns:o="urn:schemas-microsoft-com:office:office" xmlns:x="urn:schemas-microsoft-com:office:excel" xmlns="http://www.w3.org/TR/REC-html40">
<head>
  <meta charset="UTF-8" />
  <meta name="ProgId" content="Excel.Sheet" />
  <meta name="Generator" content="IPAMonitoring" />
  <style>
    body { font-family: Segoe UI, Arial, sans-serif; margin: 16px; color: #0f172a; }
    h2 { margin: 0 0 6px; font-size: 18px; }
    p { margin: 0 0 12px; color: #334155; }
    table { border-collapse: collapse; width: 100%; }
    th, td { border: 1px solid #cbd5e1; padding: 7px 9px; font-size: 12px; vertical-align: top; }
    th { background: #0b3556; color: #f8fafc; font-weight: 700; text-transform: uppercase; }
    tr:nth-child(even) td { background: #f8fafc; }
  </style>
</head>
<body>
  <h2>${escapeHtml(params.sheetName)}</h2>
  <p>Сформировано: ${escapeHtml(generatedAt)}</p>
  <table>
    <thead><tr>${headerHtml}</tr></thead>
    <tbody>${rowsHtml}</tbody>
  </table>
</body>
</html>`;

  const blob = new Blob(["\ufeff", html], { type: "application/vnd.ms-excel;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = sanitizeFileName(params.fileName) || "export.xls";
  link.click();
  URL.revokeObjectURL(url);
}
