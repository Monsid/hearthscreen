import { create } from "zustand";
import { persist } from "zustand/middleware";
import { parseQueueDump, type QueueItem } from "@/lib/youtube";

const MAX_QUEUE = 80;

type HearthState = {
  queue: QueueItem[];
  currentKey: string | null;
  play: (item: QueueItem) => void;
  remove: (key: string) => void;
  clear: () => void;
  importDump: (text: string) => number;
};

export const useHearth = create<HearthState>()(
  persist(
    (set, get) => ({
      queue: [],
      currentKey: null,
      play: (item) => {
        set((state) => {
          const exists = state.queue.some((entry) => entry.key === item.key);
          const queue = exists
            ? state.queue.map((entry) => (entry.key === item.key ? { ...entry, ...item } : entry))
            : [item, ...state.queue].slice(0, MAX_QUEUE);
          return { queue, currentKey: item.key };
        });
      },
      remove: (key) => {
        set((state) => {
          const queue = state.queue.filter((entry) => entry.key !== key);
          const currentKey =
            state.currentKey === key ? (queue[0]?.key ?? null) : state.currentKey;
          return { queue, currentKey };
        });
      },
      clear: () => set({ queue: [], currentKey: null }),
      importDump: (text) => {
        const incoming = parseQueueDump(text);
        if (incoming.length === 0) return 0;
        const seen = new Set(get().queue.map((entry) => entry.key));
        const fresh = incoming.filter((item) => {
          if (seen.has(item.key)) return false;
          seen.add(item.key);
          return true;
        });
        set((state) => ({
          queue: [...fresh, ...state.queue].slice(0, MAX_QUEUE),
          currentKey: state.currentKey ?? fresh[0]?.key ?? state.queue[0]?.key ?? null,
        }));
        return fresh.length;
      },
    }),
    { name: "hearthscreen", skipHydration: true },
  ),
);
