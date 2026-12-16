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

export interface AvatarUploadFile {
  uri: string;
  name: string;
  type: string;
  file?: Blob | File;
}

export const userApi = {
  getMe: async () => (await api.get<UserProfile>("/api/users/me")).data,

  updateMe: async (input: UpdateProfileInput) =>
    (await api.put<UserProfile>("/api/users/me", input)).data,

  uploadAvatar: async (file: AvatarUploadFile) => {
    const formData = new FormData();

    if (file.file) {
      formData.append("file", file.file, file.name);
    } else {
      formData.append("file", {
        uri: file.uri,
        name: file.name,
        type: file.type,
      } as unknown as Blob);
    }

    return (await api.post<UserProfile>("/api/users/me/avatar", formData)).data;
  },

  deleteAvatar: async () =>
    (await api.delete<UserProfile>("/api/users/me/avatar")).data,
};
