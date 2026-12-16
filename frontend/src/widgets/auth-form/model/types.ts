export type AuthMode = "login" | "register";

export interface AuthFormValues {
  userName: string;
  displayName: string;
  email: string;
  password: string;
  confirmation: string;
}
