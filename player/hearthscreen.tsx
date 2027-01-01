import { useEffect, useRef, useState, type FormEvent, type PointerEvent as ReactPointerEvent } from "react";
import { Flame, Github, GripHorizontal, ListPlus, Play, Search, X } from "lucide-react";
import { useHearth } from "@/lib/hearth-store";
import { resolveYouTube, searchYouTube } from "@/lib/youtube-search";
import {
  HEARTH_PICKS,
  SEARCH_CHIPS,
  embedSrc,
  formatQueueDump,
  parseYouTube,
  thumbUrl,
  toItem,
  type QueueItem,
  type SearchHit,
} from "@/lib/youtube";

export function Hearthscreen() {
  const queue = useHearth((state) => state.queue);
  const currentKey = useHearth((state) => state.currentKey);
  const play = useHearth((state) => state.play);
  const remove = useHearth((state) => state.remove);
  const clear = useHearth((state) => state.clear);
  const importDump = useHearth((state) => state.importDump);

  const [query, setQuery] = useState("");
  const [link, setLink] = useState("");
  const [hits, setHits] = useState<SearchHit[]>([]);
  const [searching, setSearching] = useState(false);
  const [searchError, setSearchError] = useState("");
  const [notice, setNotice] = useState("");
  const [popOpen, setPopOpen] = useState(false);
  const [dump, setDump] = useState("");
  const [importNote, setImportNote] = useState("");

  useEffect(() => {
    void useHearth.persist.rehydrate();
  }, []);

  const current = queue.find((item) => item.key === currentKey) ?? null;

  function openItem(item: QueueItem) {
    play(item);
    setPopOpen(true);
    setNotice("");
  }

  async function runSearch(next: string) {
    const trimmed = next.trim();
    setQuery(trimmed);
    setSearchError("");
    setNotice("");
    if (trimmed.length < 2) {
      setSearchError("Type a little more to search.");
      return;
    }
    setSearching(true);
    try {
      const found = await searchYouTube({ data: { query: trimmed } });
      setHits(found);
      if (found.length === 0) setSearchError("Nothing came back. Try another phrase, or paste a link.");
    } catch (error) {
      setHits([]);
      setSearchError(error instanceof Error ? error.message : "Search failed. Paste a link instead.");
    } finally {
      setSearching(false);
    }
  }

  function onSearch(event: FormEvent) {
    event.preventDefault();
    void runSearch(query);
  }

  async function onPasteLink(event: FormEvent) {
    event.preventDefault();
    const parsed = parseYouTube(link);
    if (!parsed) {
      setNotice("Paste a full YouTube link, or an 11-character video id.");
      return;
    }
    setNotice("");
    setLink("");
    if (parsed.kind === "playlist") {
      openItem(toItem("playlist", parsed.id, "Playlist"));
      return;
    }
    openItem(toItem("video", parsed.id, "YouTube video"));
    const meta = await resolveYouTube({ data: { id: parsed.id } });
    openItem(toItem("video", parsed.id, meta.title, meta.author));
  }

  async function copyDump() {
    const text = formatQueueDump(queue);
    setDump(text);
    try {
      await navigator.clipboard.writeText(text);
      setImportNote("Queue copied. In the addon, you can keep your own list with /hs.");
    } catch {
      setImportNote("Select the list below and copy it.");
    }
  }

  function onImport() {
    const added = importDump(dump);
    setImportNote(added > 0 ? `Added ${added} to the queue.` : "Nothing new in that list.");
  }

  return (
    <div className="min-h-dvh bg-ink text-parchment">
      <div className="h-1 bg-gold" />
      <main className="mx-auto flex max-w-3xl flex-col gap-5 px-4 py-5">
        <header className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-xs font-semibold tracking-widest text-ember uppercase">Same screen as Warcraft</p>
            <h1 className="font-display text-2xl tracking-wide text-gold">Hearthscreen</h1>
            <p className="mt-1 text-sm leading-relaxed text-ash">
              Pick a video. A small window opens. Drag it over the game.
            </p>
          </div>
          <Flame className="mt-1 size-6 shrink-0 text-ember" aria-hidden="true" />
        </header>

        <form onSubmit={onPasteLink} className="flex flex-col gap-2 sm:flex-row">
          <label htmlFor="yt-link" className="sr-only">
            YouTube link
          </label>
          <input
            id="yt-link"
            value={link}
            onChange={(event) => setLink(event.target.value)}
            placeholder="Paste a YouTube link"
            suppressHydrationWarning
            className="h-11 min-w-0 flex-1 rounded-inn border border-line bg-stone px-3 text-base text-parchment outline-none placeholder:text-ash focus:border-gold"
          />
          <button
            type="submit"
            className="inline-flex h-11 items-center justify-center gap-2 rounded-inn bg-ember px-4 font-semibold text-ink hover:bg-gold"
          >
            <Play className="size-4" aria-hidden="true" />
            Play
          </button>
        </form>
        {notice ? (
          <p className="text-sm text-ember" role="status">
            {notice}
          </p>
        ) : null}

        <form onSubmit={onSearch} className="flex flex-col gap-2">
          <label htmlFor="yt-search" className="text-sm font-semibold text-parchment">
            Search YouTube
          </label>
          <div className="flex gap-2">
            <input
              id="yt-search"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Tavern music, a guide, a patch note"
              suppressHydrationWarning
              className="h-11 min-w-0 flex-1 rounded-inn border border-line bg-hearth px-3 text-base text-parchment outline-none placeholder:text-ash focus:border-gold"
            />
            <button
              type="submit"
              className="inline-flex h-11 shrink-0 items-center gap-2 rounded-inn bg-gold px-3 font-semibold text-ink hover:bg-parchment"
            >
              <Search className="size-4" aria-hidden="true" />
              Search
            </button>
          </div>
          <div className="flex flex-wrap gap-2">
            {SEARCH_CHIPS.map((chip) => (
              <button
                key={chip}
                type="button"
                onClick={() => void runSearch(chip)}
                className="inline-flex h-11 items-center rounded-full border border-line bg-stone px-3 text-sm text-ash hover:border-gold hover:text-parchment"
              >
                {chip}
              </button>
            ))}
          </div>
        </form>

        {searchError ? (
          <p className="text-sm text-ember" role="status">
            {searchError}
          </p>
        ) : null}

        <section className="flex flex-col gap-2" aria-label="Search results">
          <h2 className="font-display text-sm tracking-wide text-gold">
            {searching ? "Looking…" : hits.length > 0 ? "Results" : "On the hearth"}
          </h2>
          {searching ? (
            <div className="flex flex-col gap-2" aria-hidden="true">
              <div className="h-16 animate-pulse rounded-inn bg-hearth motion-reduce:animate-none" />
              <div className="h-16 animate-pulse rounded-inn bg-hearth motion-reduce:animate-none" />
            </div>
          ) : hits.length > 0 ? (
            <ul className="flex flex-col gap-2">
              {hits.map((hit) => (
                <li key={hit.id}>
                  <HitRow
                    hit={hit}
                    active={popOpen && current?.id === hit.id}
                    onPlay={() => openItem(toItem("video", hit.id, hit.title, hit.author))}
                  />
                </li>
              ))}
            </ul>
          ) : (
            <ul className="flex flex-col gap-2">
              {HEARTH_PICKS.map((item) => (
                <li key={item.key}>
                  <button
                    type="button"
                    onClick={() => openItem(item)}
                    className="flex min-h-11 w-full items-center gap-3 rounded-inn border border-line bg-stone p-2 text-left hover:border-gold"
                  >
                    <Thumb id={item.id} />
                    <span className="min-w-0">
                      <span className="block text-sm font-semibold leading-snug text-parchment">{item.title}</span>
                      <span className="block text-xs text-ash">{item.author}</span>
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="flex flex-col gap-2">
          <div className="flex items-center justify-between gap-2">
            <h2 className="font-display text-sm tracking-wide text-gold">Queue</h2>
            {queue.length > 0 ? (
              <button type="button" onClick={clear} className="text-sm text-ash hover:text-ember">
                Clear
              </button>
            ) : null}
          </div>
          {queue.length === 0 ? (
            <p className="text-sm leading-relaxed text-ash">Nothing queued yet. Search, or paste a link.</p>
          ) : (
            <ul className="flex flex-col gap-1">
              {queue.map((item) => {
                const active = popOpen && item.key === currentKey;
                return (
                  <li key={item.key} className="flex items-stretch gap-1">
                    <button
                      type="button"
                      onClick={() => openItem(item)}
                      className={
                        "flex min-h-11 min-w-0 flex-1 items-center gap-2 rounded-inn px-2 text-left " +
                        (active ? "bg-hearth text-gold" : "text-parchment hover:bg-stone")
                      }
                    >
                      <Play className="size-4 shrink-0" aria-hidden="true" />
                      <span className="truncate text-sm">{item.title}</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        remove(item.key);
                        if (item.key === currentKey) setPopOpen(false);
                      }}
                      className="inline-flex size-11 shrink-0 items-center justify-center rounded-inn text-ash hover:bg-stone hover:text-ember"
                      aria-label={`Remove ${item.title}`}
                    >
                      <X className="size-4" aria-hidden="true" />
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
        </section>

        <details className="rounded-inn border border-line bg-stone p-3">
          <summary className="cursor-pointer text-sm font-semibold text-parchment">
            Addon queue from World of Warcraft
          </summary>
          <p className="mt-2 text-sm leading-relaxed text-ash">
            The addon on GitHub keeps a list inside the game with <span className="text-gold">/hs</span>. It
            cannot play video. Export there, paste the list here.
          </p>
          <textarea
            value={dump}
            onChange={(event) => setDump(event.target.value)}
            rows={4}
            spellCheck={false}
            suppressHydrationWarning
            placeholder={"HS1\nv|videoId|Title"}
            className="mt-2 w-full rounded-inn border border-line bg-ink px-3 py-2 font-mono text-xs leading-relaxed text-parchment outline-none focus:border-gold"
          />
          <div className="mt-2 flex flex-wrap gap-2">
            <button
              type="button"
              onClick={onImport}
              className="inline-flex h-11 items-center gap-2 rounded-inn border border-gold px-3 text-sm font-semibold text-gold hover:bg-hearth"
            >
              <ListPlus className="size-4" aria-hidden="true" />
              Import
            </button>
            <button
              type="button"
              onClick={() => void copyDump()}
              disabled={queue.length === 0}
              className="inline-flex h-11 items-center rounded-inn border border-line px-3 text-sm text-ash hover:text-parchment disabled:opacity-40"
            >
              Copy this queue
            </button>
          </div>
          {importNote ? <p className="mt-2 text-sm text-ash">{importNote}</p> : null}
          <a
            href="https://github.com/Monsid/hearthscreen"
            className="mt-3 inline-flex items-center gap-2 text-sm font-semibold text-gold hover:text-parchment"
          >
            <Github className="size-4" aria-hidden="true" />
            Monsid/hearthscreen
          </a>
        </details>
      </main>
      {popOpen && current ? <VideoPop item={current} onClose={() => setPopOpen(false)} /> : null}
    </div>
  );
}

function VideoPop({ item, onClose }: { item: QueueItem; onClose: () => void }) {
  const [pos, setPos] = useState<{ x: number; y: number } | null>(null);
  const drag = useRef<{ dx: number; dy: number } | null>(null);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape") onClose();
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  function onPointerDown(event: ReactPointerEvent<HTMLElement>) {
    const shell = event.currentTarget.parentElement;
    if (!shell) return;
    const rect = shell.getBoundingClientRect();
    drag.current = { dx: event.clientX - rect.left, dy: event.clientY - rect.top };
    setPos({ x: rect.left, y: rect.top });
    event.currentTarget.setPointerCapture(event.pointerId);
  }

  function onPointerMove(event: ReactPointerEvent<HTMLElement>) {
    if (!drag.current) return;
    const shell = event.currentTarget.parentElement;
    const width = shell?.offsetWidth ?? 320;
    const height = shell?.offsetHeight ?? 200;
    const x = Math.min(Math.max(0, window.innerWidth - width), Math.max(0, event.clientX - drag.current.dx));
    const y = Math.min(Math.max(0, window.innerHeight - height), Math.max(0, event.clientY - drag.current.dy));
    setPos({ x, y });
  }

  function onPointerUp() {
    drag.current = null;
  }

  return (
    <div
      role="dialog"
      aria-label={item.title}
      className={"video-pop fixed z-50 overflow-hidden rounded-inn border border-gold-dim bg-ink shadow-lg " + (pos ? "" : "right-4 bottom-4")}
      style={pos ? { left: pos.x, top: pos.y } : undefined}
    >
      <div
        className="flex h-11 cursor-grab items-center gap-2 border-b border-line bg-stone px-2 active:cursor-grabbing"
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
      >
        <GripHorizontal className="size-4 shrink-0 text-gold-dim" aria-hidden="true" />
        <p className="min-w-0 flex-1 truncate text-sm font-semibold text-parchment">{item.title}</p>
        <button
          type="button"
          onClick={onClose}
          onPointerDown={(event) => event.stopPropagation()}
          className="inline-flex size-11 shrink-0 items-center justify-center rounded-inn text-ash hover:bg-hearth hover:text-parchment"
          aria-label="Close video"
        >
          <X className="size-4" aria-hidden="true" />
        </button>
      </div>
      <div className="relative aspect-video bg-ink">
        <iframe
          key={item.key}
          title={item.title}
          src={embedSrc(item)}
          className="absolute inset-0 h-full w-full border-0"
          allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
          allowFullScreen
          referrerPolicy="strict-origin-when-cross-origin"
        />
      </div>
    </div>
  );
}

function Thumb({ id }: { id: string }) {
  return (
    <img
      src={thumbUrl(id)}
      alt=""
      width={96}
      height={54}
      className="h-12 w-20 shrink-0 rounded-sm bg-ink object-cover"
    />
  );
}

function HitRow({ hit, active, onPlay }: { hit: SearchHit; active: boolean; onPlay: () => void }) {
  return (
    <button
      type="button"
      onClick={onPlay}
      className={
        "flex min-h-11 w-full items-center gap-3 rounded-inn border p-2 text-left " +
        (active ? "border-gold bg-hearth" : "border-line bg-stone hover:border-gold")
      }
    >
      <Thumb id={hit.id} />
      <span className="min-w-0">
        <span className="block text-sm font-semibold leading-snug text-parchment">{hit.title}</span>
        <span className="block truncate text-xs text-ash">
          {[hit.author, hit.duration, hit.views].filter(Boolean).join(" · ")}
        </span>
      </span>
    </button>
  );
}
