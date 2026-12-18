import { api } from "./http";

export interface UserProfile {
  id: string;
  username: string;
  displayName: string;
  email: string;
  avatarUrl: string | null;
  description: string | null;
  createdAt: string;
}

export interface UpdateProfileInput {
  username: string;
  displayName: string;
  description: string | null;
}

export const userApi = {
  getMe: async () => (await api.get<UserProfile>("/api/users/me")).data,

  updateMe: async (input: UpdateProfileInput) =>
    (await api.put<UserProfile>("/api/users/me", input)).data,

  uploadAvatar: async (file: File) => {
    const formData = new FormData();
    formData.append("file", file);

    return (await api.post<UserProfile>("/api/users/me/avatar", formData)).data;
  },

  deleteAvatar: async () => (await api.delete<UserProfile>("/api/users/me/avatar")).data,

  getAvatar: async (avatarUrl: string) =>
    (await api.get<Blob>(avatarUrl, { responseType: "blob" })).data,
};

export type PublicUser = Omit<UserProfile, "email">;

export async function getPublicUser(userId: string, signal?: AbortSignal) {
  return (await api.get<PublicUser>(`/api/user/${encodeURIComponent(userId)}`, { signal })).data;
}
