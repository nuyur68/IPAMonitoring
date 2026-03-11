export function normalizeSearchValue(value: unknown): string {
  return String(value ?? "")
    .toLowerCase()
    .replaceAll("ё", "е")
    .replace(/[^\p{L}\p{N}\s./:-]+/gu, " ")
    .replace(/\s+/g, " ")
    .trim();
}

export function matchesSmartSearch(query: string, values: unknown[]): boolean {
  const normalizedQuery = normalizeSearchValue(query);
  if (!normalizedQuery) {
    return true;
  }

  const tokens = normalizedQuery.split(" ").filter(Boolean);
  const haystack = values.map((value) => normalizeSearchValue(value)).join(" ");

  return tokens.every((token) => haystack.includes(token));
}
