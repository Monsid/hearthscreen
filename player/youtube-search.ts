import { createServerFn } from "@tanstack/react-start";
import type { SearchHit } from "@/lib/youtube";

function textOf(node: unknown): string {
  if (!node || typeof node !== "object") return "";
  const record = node as { simpleText?: unknown; runs?: { text?: unknown }[] };
  if (typeof record.simpleText === "string") return record.simpleText;
  if (Array.isArray(record.runs)) {
    return record.runs.map((run) => (typeof run.text === "string" ? run.text : "")).join("");
  }
  return "";
}

function collectHits(node: unknown, hits: SearchHit[], seen: Set<string>) {
  if (!node || typeof node !== "object" || hits.length >= 12) return;
  if (Array.isArray(node)) {
    for (const entry of node) collectHits(entry, hits, seen);
    return;
  }
  const record = node as Record<string, unknown>;
  const videoId = record.videoId;
  if (typeof videoId === "string" && /^[\w-]{11}$/.test(videoId) && !seen.has(videoId)) {
    const title = textOf(record.title);
    if (title) {
      seen.add(videoId);
      hits.push({
        id: videoId,
        title,
        author: textOf(record.ownerText) || textOf(record.shortBylineText),
        duration: textOf(record.lengthText),
        views: textOf(record.viewCountText) || textOf(record.shortViewCountText),
      });
    }
  }
  if (hits.length >= 12) return;
  for (const value of Object.values(record)) collectHits(value, hits, seen);
}

export const searchYouTube = createServerFn({ method: "POST" })
  .validator((input: unknown) => {
    const query =
      input && typeof input === "object" && "query" in input && typeof input.query === "string"
        ? input.query.trim()
        : "";
    if (query.length < 2) throw new Error("Type a little more to search.");
    if (query.length > 120) throw new Error("That search is too long.");
    return { query };
  })
  .handler(async ({ data }): Promise<SearchHit[]> => {
    const response = await fetch("https://www.youtube.com/youtubei/v1/search?prettyPrint=false", {
      method: "POST",
      headers: { "content-type": "application/json" },
      signal: AbortSignal.timeout(12_000),
      body: JSON.stringify({
        context: {
          client: {
            clientName: "WEB",
            clientVersion: "2.20260101.00.00",
            hl: "en",
            gl: "US",
          },
        },
        query: data.query,
      }),
    });
    if (!response.ok) throw new Error("YouTube search is unavailable right now. Paste a link instead.");
    const json: unknown = await response.json();
    const hits: SearchHit[] = [];
    collectHits(json, hits, new Set());
    return hits;
  });

export const resolveYouTube = createServerFn({ method: "POST" })
  .validator((input: unknown) => {
    const id =
      input && typeof input === "object" && "id" in input && typeof input.id === "string"
        ? input.id.trim()
        : "";
    if (!/^[\w-]{11}$/.test(id)) throw new Error("That is not a YouTube video link.");
    return { id };
  })
  .handler(async ({ data }) => {
    const endpoint = `https://www.youtube.com/oembed?format=json&url=${encodeURIComponent(
      `https://www.youtube.com/watch?v=${data.id}`,
    )}`;
    try {
      const response = await fetch(endpoint, { signal: AbortSignal.timeout(8_000) });
      if (!response.ok) return { title: "YouTube video", author: "" };
      const json = (await response.json()) as { title?: unknown; author_name?: unknown };
      return {
        title: typeof json.title === "string" && json.title.trim() ? json.title : "YouTube video",
        author: typeof json.author_name === "string" ? json.author_name : "",
      };
    } catch {
      return { title: "YouTube video", author: "" };
    }
  });
