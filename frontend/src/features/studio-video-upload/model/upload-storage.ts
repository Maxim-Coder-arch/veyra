import type { VideoFields } from "@/entities/video/studio";

export interface SavedUpload {
  userId: string;
  id: string;
  fingerprint?: string;
  updatedAt: number;
  metadata?: VideoFields;
  file?: File;
  paused?: boolean;
  cancelPending?: boolean;
}

const storeName = "sessions";

async function transact<T>(mode: IDBTransactionMode, operation: (store: IDBObjectStore) => IDBRequest<T>) {
  const db = await new Promise<IDBDatabase>((resolve, reject) => {
    const open = indexedDB.open("veyra-video-uploads", 1);
    open.onupgradeneeded = () => {
      const store = open.result.createObjectStore(storeName, { keyPath: ["userId", "id"] });
      store.createIndex("userId", "userId");
    };
    open.onsuccess = () => resolve(open.result);
    open.onerror = () => reject(open.error);
  });

  try {
    return await new Promise<T>((resolve, reject) => {
      const tx = db.transaction(storeName, mode);
      const request = operation(tx.objectStore(storeName));
      tx.oncomplete = () => resolve(request.result);
      tx.onabort = () => reject(tx.error ?? request.error);
      tx.onerror = () => reject(tx.error ?? request.error);
    });
  } finally {
    db.close();
  }
}

export function readSavedUploads(userId: string): Promise<SavedUpload[]> {
  return transact("readonly", (store) => store.index("userId").getAll(userId));
}

export function writeSavedUpload(data: SavedUpload) {
  return transact("readwrite", (store) => store.put(data));
}

export function removeSavedUpload(userId: string, id: string) {
  return transact("readwrite", (store) => store.delete([userId, id]));
}
