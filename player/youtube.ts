export type MediaKind = "video" | "playlist";

export type QueueItem = {
  key: string;
  kind: MediaKind;
  id: string;
  title: string;
  author: string;
};

export type SearchHit = {
  id: string;
  title: string;
  author: string;
  duration: string;
  views: string;
};

const VIDEO_ID = /^[\w-]{11}$/;
const LIST_ID = /^[\w-]+$/;

export function itemKey(kind: MediaKind, id: string): string {
  return `${kind}:${id}`;
}

export function parseYouTube(raw: string): { kind: MediaKind; id: string } | null {
  const text = raw.trim();
  if (!text) return null;
  if (VIDEO_ID.test(text)) return { kind: "video", id: text };

  let url: URL;
  try {
    url = new URL(text.startsWith("http://") || text.startsWith("https://") ? text : `https://${text}`);
  } catch {
    return null;
  }

  const host = url.hostname.replace(/^www\./, "").replace(/^m\./, "");
  const youtube =
    host === "youtu.be" ||
    host === "youtube.com" ||
    host === "music.youtube.com" ||
    host === "youtube-nocookie.com";
  if (!youtube) return null;

  if (host === "youtu.be") {
    const id = url.pathname.split("/").filter(Boolean)[0] ?? "";
    if (VIDEO_ID.test(id)) return { kind: "video", id };
    return null;
  }

  const v = url.searchParams.get("v");
  if (v && VIDEO_ID.test(v)) return { kind: "video", id: v };

  const parts = url.pathname.split("/").filter(Boolean);
  if (parts[0] === "embed" || parts[0] === "shorts" || parts[0] === "live" || parts[0] === "v") {
    const id = parts[1] ?? "";
    if (VIDEO_ID.test(id)) return { kind: "video", id };
  }

  const list = url.searchParams.get("list");
  if (list && LIST_ID.test(list) && list.length > 8) return { kind: "playlist", id: list };
  return null;
}

export function embedSrc(item: QueueItem): string {
  const params = "autoplay=1&rel=0&modestbranding=1";
  if (item.kind === "playlist") {
    return `https://www.youtube-nocookie.com/embed/videoseries?list=${encodeURIComponent(item.id)}&${params}`;
  }
  return `https://www.youtube-nocookie.com/embed/${encodeURIComponent(item.id)}?${params}`;
}

export function watchUrl(item: QueueItem): string {
  if (item.kind === "playlist") return `https://www.youtube.com/playlist?list=${encodeURIComponent(item.id)}`;
  return `https://www.youtube.com/watch?v=${encodeURIComponent(item.id)}`;
}

export function thumbUrl(id: string): string {
  return `https://i.ytimg.com/vi/${id}/mqdefault.jpg`;
}

export function toItem(kind: MediaKind, id: string, title: string, author = ""): QueueItem {
  return {
    key: itemKey(kind, id),
    kind,
    id,
    title: title.trim() || (kind === "playlist" ? "Playlist" : "YouTube video"),
    author: author.trim(),
  };
}

/** Addon export, and also one YouTube link per line. */
export function parseQueueDump(text: string): QueueItem[] {
  const lines = text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter(Boolean);
  if (lines.length === 0) return [];
  const body = lines[0] === "HS1" ? lines.slice(1) : lines;
  const items: QueueItem[] = [];
  for (const line of body) {
    if (line.startsWith("v|") || line.startsWith("p|")) {
      const [flag, id, ...rest] = line.split("|");
      const kind: MediaKind = flag === "p" ? "playlist" : "video";
      if (!id) continue;
      if (kind === "video" && !VIDEO_ID.test(id)) continue;
      if (kind === "playlist" && !LIST_ID.test(id)) continue;
      items.push(toItem(kind, id, rest.join("|").trim() || id));
      continue;
    }
    const parsed = parseYouTube(line);
    if (parsed) items.push(toItem(parsed.kind, parsed.id, parsed.id));
  }
  return items;
}

export function formatQueueDump(items: QueueItem[]): string {
  const lines = items.map((item) => {
    const flag = item.kind === "playlist" ? "p" : "v";
    const title = item.title.replace(/[\r\n|]/g, " ").trim();
    return `${flag}|${item.id}|${title}`;
  });
  return ["HS1", ...lines].join("\n");
}

export const HEARTH_PICKS: QueueItem[] = [
  toItem(
    "video",
    "G2dq7zL-O5g",
    "Tavern Music Compilation — Taverns of Azeroth",
    "Fantastic Relax Music",
  ),
  toItem(
    "video",
    "siGaJvUTqGI",
    "Goldshire Tavern music — 20 minutes, in-game",
    "Blizzard Fields",
  ),
];

export const SEARCH_CHIPS = ["Tavern music", "Stormwind ambience", "Raid guide", "Warcraft lore"];
